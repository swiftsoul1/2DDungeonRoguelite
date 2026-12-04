public enum UpgradeKind { Strength, Agility, Constitution, Armor }

public sealed class UpgradeCard
{
    public string Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public UpgradeKind Kind { get; private set; }

    internal UpgradeCard(string id, string title, string description, UpgradeKind kind)
    {
        Id = id; Title = title; Description = description; Kind = kind;
    }
}
