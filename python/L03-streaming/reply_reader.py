"""Reading one streamed reply.

The events of one reply arrive in this order:

  message_start
    content_block_start, content_block_delta..., content_block_stop   (once per block)
  message_delta      <- the stop reason and the output token count
  message_stop       <- only now is the reply finished
"""

import time
from dataclasses import dataclass
from typing import Callable

import anthropic
from anthropic.types import Message

import settings


@dataclass
class StreamedReply:
    """What one streamed reply turned into."""

    text: str = ""  # what reached the screen
    stop_reason: str = ""  # "" if we never heard one
    message: Message | None = None  # the assembled message, only if the stream finished
    first_text_seconds: float | None = None  # how long the user waited to see something
    total_seconds: float = 0.0
    failure: str | None = None  # why the stream broke, if it did


def request_for(history: list[dict], max_tokens: int) -> dict:
    """One place that builds the request, so the chat and the evals send exactly the same thing."""
    return {
        "model": settings.MODEL,
        "max_tokens": max_tokens,
        "system": settings.SYSTEM_PROMPT,
        "messages": history,
    }


def read_naive(client: anthropic.Anthropic, request: dict, on_text: Callable[[str], None]) -> StreamedReply:
    """THE BUG, kept so you can watch it fail. It treats the end of the first block
    as the end of the reply. If that block is thinking, the user sees nothing."""
    reply = StreamedReply()
    started = time.perf_counter()

    with client.messages.stream(**request) as stream:
        for event in stream:
            if event.type == "content_block_delta" and event.delta.type == "text_delta":
                if reply.first_text_seconds is None:
                    reply.first_text_seconds = time.perf_counter() - started
                reply.text += event.delta.text
                on_text(event.delta.text)
            elif event.type == "content_block_stop":
                break  # "done!" It isn't: more blocks and the stop reason are still coming.

    reply.total_seconds = time.perf_counter() - started
    return reply


def read(
    client: anthropic.Anthropic,
    request: dict,
    on_text: Callable[[str], None],
    on_event: Callable[[object], None] | None = None,
    drop_after: int = 0,  # for the demo: cut the stream after this many pieces of text
) -> StreamedReply:
    """The fix: read to the end of the stream, and only call it finished at message_stop."""
    reply = StreamedReply()
    started = time.perf_counter()
    finished = False
    pieces = 0

    try:
        with client.messages.stream(**request) as stream:
            for event in stream:
                if on_event:
                    on_event(event)

                if event.type == "content_block_delta" and event.delta.type == "text_delta":
                    if reply.first_text_seconds is None:
                        reply.first_text_seconds = time.perf_counter() - started
                    reply.text += event.delta.text
                    on_text(event.delta.text)
                    pieces += 1
                    if pieces == drop_after:
                        raise ConnectionError("Simulated: the connection dropped.")
                elif event.type == "message_stop":
                    finished = True
                # Every other event is ignored on purpose, including types added to the API later.

            # The SDK's helper has rebuilt the whole Message from those events.
            if finished:
                reply.message = stream.get_final_message()
                reply.stop_reason = reply.message.stop_reason or ""
            else:
                # No error was raised: the response just ended early.
                reply.failure = "The stream ended before message_stop."
    except anthropic.AuthenticationError:
        raise  # a key problem, not a broken stream
    except (anthropic.APIError, ConnectionError) as error:
        # An error event or a dropped connection. Keep what arrived.
        reply.failure = str(error)

    reply.total_seconds = time.perf_counter() - started
    return reply
