using System.Collections.Generic;

namespace KorDB.Model
{
    public class MobDB
    {
        public Header Header { get; set; }
        public List<Body> Body { get; set; }
    }

    public class Header
    {
        public string Type { get; set; }
        public int Version { get; set; }
    }

    public class Body
    {
        public int Id { get; set; }
        public string AegisName { get; set; }
        public string Name { get; set; }
        public string JapaneseName { get; set; }
        public int? Level { get; set; }
        public int? Hp { get; set; }
        public int? Sp { get; set; }
        public int? BaseExp { get; set; }
        public int? JobExp { get; set; }
        public int? MvpExp { get; set; }
        public int? Attack { get; set; }
        public int? Attack2 { get; set; }
        public int? Defense { get; set; }
        public int? MagicDefense { get; set; }
        public int? Resistance { get; set; }
        public int? MagicResistance { get; set; }
        public int? Str { get; set; }
        public int? Agi { get; set; }
        public int? Vit { get; set; }
        public int? Int { get; set; }
        public int? Dex { get; set; }
        public int? Luk { get; set; }
        public int? AttackRange { get; set; }
        public int? SkillRange { get; set; }
        public int? ChaseRange { get; set; }
        public string Size { get; set; }
        public string Race { get; set; }
        public Dictionary<string, bool> RaceGroups { get; set; }
        public string Element { get; set; }
        public int? ElementLevel { get; set; }
        public int? WalkSpeed { get; set; }
        public int? AttackDelay { get; set; }
        public int? AttackMotion { get; set; }
        public int? ClientAttackMotion { get; set; }
        public int? DamageMotion { get; set; }
        public int? DamageTaken { get; set; }
        public int? GroupId { get; set; }
        public string Title { get; set; } 
        public string Ai { get; set; }
        public string Class { get; set; }
        public Dictionary<string, bool> Modes { get; set; }
        public List<MvpDrops> MvpDrops { get; set; }
        public List<Drops> Drops { get; set; }
    }

    public class Drops
    {
        public string Item { get; set; }
        public int Rate { get; set; }
        public bool? StealProtected { get; set; }
        public string RandomOptionGroup { get; set; }
        public int? Index { get; set; }
    }

    public class MvpDrops
    {
        public string Item { get; set; }
        public int Rate { get; set; }
        public string RandomOptionGroup { get; set; }
        public int? Index { get; set; }
    }

}
