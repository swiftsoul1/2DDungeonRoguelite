// First armored castle knight. Shield defense currently uses ordinary flat armor.
public sealed class CorruptedKnight : Enemy
{
    public CorruptedKnight(int x, int y, int health = 18, int damage = 4, int armor = 2)
        : base("Corrupted knight", x, y, health, damage, 1, 1, armor, experienceReward: 20) { }
}
