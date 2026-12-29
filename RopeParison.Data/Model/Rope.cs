using RopeParison.Protocol;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;

namespace RopeParison.Data.Model
{
    public class Rope
    {
        public int RopeId { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        public string? Name { get; set; }
        public int BrandId { get; set; }
        public virtual Brand Brand { get; set; } = null!; // Required navigation populated by EF.
        public Category Category { get; set; }

        public double Diameter { get; set; }
        public double MassPerUnitLength { get; set; }
        public double? SheathPercentage { get; set; } //Nullable. Often not specified.

        //Nullable. Not all ropes have values for all ImpactForce, StaticElong, DynamicElong, DropsBefore options.
        public double? ImpactForce55kgOneStrand { get; set; }
        public double? ImpactForce80kgOneStrand { get; set; }
        public double? ImpactForce80kgTwoStrand { get; set; }

        public double? StaticElongation80kgOneStrand { get; set; }
        public double? StaticElongation80kgTwoStrand { get; set; }

        public double? DynamicElongation55kgOneStrand { get; set; }
        public double? DynamicElongation80kgOneStrand { get; set; }
        public double? DynamicElongation80kgTwoStrand { get; set; }

        public int? DropsBeforeBreak55kgOneStrand { get; set; }
        public int? DropsBeforeBreak80kgOneStrand { get; set; }
        public int? DropsBeforeBreak80kgTwoStrand { get; set; }

        public double? SheathSlippage { get; set; } //Nullable. Often not specified.

        // Virtual SQL columns. The legacy relationship remains for rollback only.
        public double? Area { get; private set; }
        public double? CoreArea { get; private set; }
        public double? CoreDiameter { get; private set; }
        public double? Density { get; private set; }
        public double? SheathArea { get; private set; }
        public double? SheathThickness { get; private set; }

        public virtual RopeCalculatedParameterSet? RopeCalculatedParameterSet { get; set; }

        public bool Verified { get; set; }

        public virtual ICollection<RopeEditSuggestion> RopeEditSuggestions { get; set; } = new List<RopeEditSuggestion>();

    }
}
