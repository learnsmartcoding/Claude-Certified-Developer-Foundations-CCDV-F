// What one turn cost: the count we made before sending, and what the API billed.
record Turn(long Counted, long Input, long Output)
{
    public decimal Cost => Settings.Cost(Input, Output);
}

static class SessionLog
{
    // Printed when a session ends. The Input column is the point of this lesson:
    // it grows every turn because every turn sends the whole history again.
    public static void Print(IReadOnlyList<Turn> turns)
    {
        if (turns.Count == 0) return;

        Console.WriteLine();
        Console.WriteLine("Session summary");
        Console.WriteLine("  Turn   Counted    Input   Output        Cost");
        for (var i = 0; i < turns.Count; i++)
        {
            var turn = turns[i];
            var cost = $"${turn.Cost:F6}";
            Console.WriteLine($"  {i + 1,4}  {turn.Counted,8}  {turn.Input,7}  {turn.Output,7}  {cost,10}");
        }

        var last = turns[^1];
        Console.WriteLine($"  Total input {turns.Sum(t => t.Input)} tokens, output {turns.Sum(t => t.Output)}, cost ${turns.Sum(t => t.Cost):F6}");
        Console.WriteLine($"  The last request held {last.Input} of {Settings.ContextWindow:N0} tokens the model can hold ({100m * last.Input / Settings.ContextWindow:F2}%).");
    }
}
