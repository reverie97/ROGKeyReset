namespace ROGKeyReset;

enum Outcome
{
    Nothing,
    Cleared,
    Restored,
    Failed
}

// works from what's true right now instead of counting plug events,
// so missed or repeated notifications can't put it in a wrong state
sealed class Resetter(Func<KeyBlocks> read, Func<KeyBlocks, bool> send)
{
    public KeyBlocks Saved { get; set; }
    public bool Restore { get; set; } = true;

    public Outcome Update(bool present)
    {
        var current = read();

        if (!present)
        {
            if (!current.Any())
                return Outcome.Nothing;
            if (!send(default))
                return Outcome.Failed;

            Saved = current;
            return Outcome.Cleared;
        }

        if (!Saved.Any())
            return Outcome.Nothing;

        // blocks already on means armoury crate got there first, its values win
        if (!Restore || current.Any())
        {
            Saved = default;
            return Outcome.Nothing;
        }

        if (!send(Saved))
            return Outcome.Failed;

        Saved = default;
        return Outcome.Restored;
    }
}
