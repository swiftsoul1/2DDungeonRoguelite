using System;
using System.Collections.Generic;

// Run-local progression. Shop unlocks and end-of-run currency are separate future systems.
public sealed class PlayerProgression
{
    private readonly Player player;
    private readonly Random random;
    private readonly HashSet<Enemy> creditedKills = new HashSet<Enemy>();
    private readonly List<UpgradeCard> offers = new List<UpgradeCard>();
    private readonly IReadOnlyList<UpgradeCard> view;
    private static readonly UpgradeCard[] basicCards = {
        new UpgradeCard("stat.strength", "Strength +1", "+1 melee damage. Does not affect bows.", UpgradeKind.Strength),
        new UpgradeCard("stat.agility", "Agility +1", "+1 ranged damage. Does not affect melee weapons.", UpgradeKind.Agility),
        new UpgradeCard("stat.constitution", "Constitution +1", "+3 maximum HP and +3 current HP. No full heal.", UpgradeKind.Constitution),
        new UpgradeCard("stat.armor", "Armor +1", "Reduce incoming damage by one more point.", UpgradeKind.Armor)
    };
    public int Level { get; private set; } = 1;
    public long Experience { get; private set; }
    public long ExperienceToNextLevel { get { return 10L * Level; } }
    public IReadOnlyList<UpgradeCard> Offers { get { return view; } }
    public bool HasChoice { get { return player.IsAlive && offers.Count > 0; } }
    public int OfferVersion { get; private set; }

    public PlayerProgression(Player player, Random random = null)
    {
        this.player = player ?? throw new ArgumentNullException(nameof(player));
        this.random = random ?? new Random();
        view = offers.AsReadOnly();
    }

    internal bool AwardKill(Enemy enemy)
    {
        if (!player.IsAlive || enemy == null || enemy.IsAlive || !creditedKills.Add(enemy)) return false;
        Experience = Math.Min(long.MaxValue - enemy.ExperienceReward, Experience) + enemy.ExperienceReward;
        PrepareOffer();
        return true;
    }

    public bool TryChooseCard(int index, int offerVersion)
    {
        if (!player.IsAlive || !HasChoice || offerVersion != OfferVersion || index < 0 || index >= offers.Count) return false;
        if (!player.ApplyUpgrade(offers[index].Kind)) return false;
        offers.Clear();
        PrepareOffer();
        return true;
    }

    private void PrepareOffer()
    {
        if (!player.IsAlive || HasChoice || Level == int.MaxValue || Experience < ExperienceToNextLevel) return;
        Experience -= ExperienceToNextLevel;
        Level++;
        OfferVersion++;
        var pool = new List<UpgradeCard>(basicCards);
        // Sample without replacement: three distinct offers, stable while the panel is open.
        for (int i = 0; i < 3; i++)
        {
            int selected = random.Next(i, pool.Count);
            UpgradeCard card = pool[selected]; pool[selected] = pool[i]; pool[i] = card;
            offers.Add(card);
        }
    }
}
