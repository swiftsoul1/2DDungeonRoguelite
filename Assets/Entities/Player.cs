using System;

public class Player : LivingEntity
{
    private readonly Random damageRandom = new Random();
    public int Strength { get; private set; } = 10;
    public int Agility { get; private set; } = 10;
    public int Constitution { get; private set; } = 10;
    public int UpgradeArmor { get; private set; }
    public PlayerProgression Progression { get; private set; }
    public Inventory Inventory { get; private set; }
    public Weapon EquippedWeapon { get; private set; }
    public Armor EquippedArmor { get; private set; }
    public override int Armor
    {
        get { return (int)Math.Min(int.MaxValue, (long)BaseArmor + UpgradeArmor + (EquippedArmor == null ? 0 : EquippedArmor.Defense)); }
    }

    public Player(string name, int xPos, int yPos, int maxHealth, int attackDamage, int armor = 0, int inventoryCapacity = 12, Random progressionRandom = null)
        : base(name, xPos, yPos, maxHealth, attackDamage, 1, 1, armor)
    {
        Inventory = new Inventory(this, inventoryCapacity);
        Progression = new PlayerProgression(this, progressionRandom);
    }

    public override void Attack(LivingEntity target)
    {
        if (target == null) throw new ArgumentNullException(nameof(target));
        if (!IsAlive || Progression.HasChoice) return;
        int bonus = EquippedWeapon != null && EquippedWeapon.IsRanged ? Agility - 10 : Strength - 10;
        AttackDamage = (int)Math.Min(int.MaxValue, (long)(EquippedWeapon == null ? BaseAttackDamage : EquippedWeapon.RollDamage(damageRandom)) + bonus);
        base.Attack(target);
    }

    public bool EquipWeapon(Weapon weapon)
    {
        if (!IsAlive || Progression.HasChoice || weapon == null || !Inventory.Contains(weapon) || EquippedWeapon == weapon) return false;
        EquippedWeapon = weapon;
        return true;
    }

    public void UnequipWeapon()
    {
        if (Progression.HasChoice) return;
        EquippedWeapon = null;
        AttackDamage = (int)Math.Min(int.MaxValue, (long)BaseAttackDamage + Strength - 10);
    }

    public bool EquipArmor(Armor armor)
    {
        if (!IsAlive || Progression.HasChoice || armor == null || !Inventory.Contains(armor) || EquippedArmor == armor) return false;
        EquippedArmor = armor;
        return true;
    }

    public void UnequipArmor() { if (!Progression.HasChoice) EquippedArmor = null; }

    internal void OnItemRemoved(InventoryItem item)
    {
        if (EquippedWeapon == item) { EquippedWeapon = null; AttackDamage = (int)Math.Min(int.MaxValue, (long)BaseAttackDamage + Strength - 10); }
        if (EquippedArmor == item) EquippedArmor = null;
    }

    internal bool ApplyUpgrade(UpgradeKind kind)
    {
        if (!IsAlive) return false;
        switch (kind)
        {
            case UpgradeKind.Strength:
                if (Strength == int.MaxValue) return false;
                Strength++; return true;
            case UpgradeKind.Agility:
                if (Agility == int.MaxValue) return false;
                Agility++; return true;
            case UpgradeKind.Constitution:
                if (Constitution == int.MaxValue || MaxHealth > int.MaxValue - 3) return false;
                Constitution++; MaxHealth += 3; ModifyHealth(3); return true;
            case UpgradeKind.Armor:
                if (UpgradeArmor == int.MaxValue) return false;
                UpgradeArmor++; return true;
            default: return false;
        }
    }
}
