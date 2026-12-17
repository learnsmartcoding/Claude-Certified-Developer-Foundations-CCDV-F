using System.Diagnostics;
using System.Text;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Helpers;
using Anthropic.Models.Messages;

// What one streamed reply turned into.
record StreamedReply(
    string Text,              // what reached the screen
    string StopReason,        // "" if we never heard one
    Message? Message,         // the assembled message, only if the stream finished
    double? FirstTextSeconds, // how long the user waited to see something
    double TotalSeconds,
    string? Failure);         // why the stream broke, if it did

// The events of one reply arrive in this order:
//
//   message_start
//     content_block_start, content_block_delta..., content_block_stop   (once per block)
//   message_delta      <- the stop reason and the output token count
//   message_stop       <- only now is the reply finished
static class ReplyReader
{
    // THE BUG, kept so you can watch it fail. It treats the end of the first block
    // as the end of the reply. If that block is thinking, the user sees nothing.
    public static async Task<StreamedReply> ReadNaive(
        AnthropicClient client, MessageCreateParams request, Action<string> onText)
    {
        var watch = Stopwatch.StartNew();
        var text = new StringBuilder();
        double? firstText = null;

        await foreach (var streamEvent in client.Messages.CreateStreaming(request))
        {
            if (streamEvent.TryPickContentBlockDelta(out var blockDelta) && blockDelta.Delta.TryPickText(out var piece))
            {
                firstText ??= watch.Elapsed.TotalSeconds;
                text.Append(piece.Text);
                onText(piece.Text);
            }
            else if (streamEvent.TryPickContentBlockStop(out _))
            {
                break; // "done!" It isn't: more blocks and the stop reason are still coming.
            }
        }

        return new(text.ToString(), "", null, firstText, watch.Elapsed.TotalSeconds, null);
    }

    // The fix: read to the end of the stream, and only call it finished at message_stop.
    public static async Task<StreamedReply> Read(
        AnthropicClient client,
        MessageCreateParams request,
        Action<string> onText,
        Action<RawMessageStreamEvent>? onEvent = null,
        int dropAfter = 0) // for the demo: cut the stream after this many pieces of text
    {
        var watch = Stopwatch.StartNew();
        var text = new StringBuilder();
        double? firstText = null;
        var finished = false;
        var pieces = 0;

        // The SDK's helper rebuilds the whole Message from the events as they pass through.
        var aggregator = new MessageContentAggregator();

        try
        {
            await foreach (var streamEvent in client.Messages.CreateStreaming(request).CollectAsync(aggregator))
            {
                onEvent?.Invoke(streamEvent);

                if (streamEvent.TryPickContentBlockDelta(out var blockDelta) && blockDelta.Delta.TryPickText(out var piece))
                {
                    firstText ??= watch.Elapsed.TotalSeconds;
                    text.Append(piece.Text);
                    onText(piece.Text);
                    if (++pieces == dropAfter) throw new IOException("Simulated: the connection dropped.");
                }
                else if (streamEvent.TryPickStop(out _)) // message_stop
                {
                    finished = true;
                }
                // Every other event is ignored on purpose, including types added to the API later.
            }
        }
        catch (AnthropicUnauthorizedException)
        {
            throw; // a key problem, not a broken stream
        }
        catch (Exception error) when (error is AnthropicException or IOException or TaskCanceledException)
        {
            // An error event, a dropped connection, or an early end. Keep what arrived.
            return new(text.ToString(), "", null, firstText, watch.Elapsed.TotalSeconds, error.Message);
        }

        var seconds = watch.Elapsed.TotalSeconds;
        if (!finished)
        {
            return new(text.ToString(), "", null, firstText, seconds, "The stream ended before message_stop.");
        }

        var message = aggregator.Message();
        return new(text.ToString(), message.StopReason?.Raw() ?? "", message, firstText, seconds, null);
    }
}
