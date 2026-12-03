namespace KorDB.Model
{
    public class Iteminfo
    {
        public int id { get; set; }
        public string unidentifiedDisplayName { get; set; }
        public string unidentifiedResourceName { get; set; }
        public string unidentifiedDescriptionName { get; set; }
        public string identifiedDisplayName { get; set; }
        public string identifiedResourceName { get; set; }
        public string identifiedDescriptionName { get; set; }
        public int slotCount { get; set; }
        public int ClassNum { get; set; }
        public bool costume { get; set; }
        public int? EffectID { get; set; }
    }
}
