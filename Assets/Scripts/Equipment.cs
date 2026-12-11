namespace CardDungeon
{
    public class Equipment
    {
        public readonly string name, description, icon;
        public readonly int tier, charge;
        public readonly float weight;
        public Equipment(string name, string description, string icon, int tier, int charge, float weight)
        { this.name=name; this.description=description; this.icon=icon; this.tier=tier; this.charge=charge; this.weight=weight; }
    }
    public class Holding
    {
        public string suit, edition; public int rank, value;
        public Holding(string suit, int rank, string edition = "")
        { this.suit=suit; this.rank=rank; this.edition=edition; value=suit=="J"?10:suit=="B"?0:rank; }
    }
}
