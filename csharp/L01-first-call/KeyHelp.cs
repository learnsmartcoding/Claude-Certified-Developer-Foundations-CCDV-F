// Called when Claude answers 401. Prints what to check instead of a stack trace.
// It describes the key (length only) and never prints the key itself.
static class KeyHelp
{
    public static int Explain()
    {
        var key = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        var baseUrl = Environment.GetEnvironmentVariable("ANTHROPIC_BASE_URL");

        if (string.IsNullOrEmpty(key))
        {
            Console.WriteLine("No API key was found.");
        }
        else if (key != key.Trim())
        {
            Console.WriteLine("The API key has a space or line break at one end.");
        }
        else
        {
            Console.WriteLine("Claude did not accept the API key (401, authentication error).");
        }
        Console.WriteLine();

        Console.WriteLine($"ANTHROPIC_API_KEY as this program sees it: {(string.IsNullOrEmpty(key) ? "not set" : $"{key.Length} characters")}");
        if (!string.IsNullOrEmpty(baseUrl))
        {
            var host = Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ? uri.Host : "an address it can't read";
            Console.WriteLine($"ANTHROPIC_BASE_URL is set, so requests go to {host}");
        }

        Console.WriteLine();
        Console.WriteLine("Check, in this order:");
        Console.WriteLine("  1. Does that match the key you saved? If not, this program has an old environment.");
        Console.WriteLine("     Quit VS Code completely and open it again. A new terminal is not enough.");
        Console.WriteLine("  2. Is the key still active at platform.claude.com/keys/api-keys? It may have expired or been deleted.");
        Console.WriteLine("  3. Was the whole key copied, with nothing added?");
        return 1;
    }
}
