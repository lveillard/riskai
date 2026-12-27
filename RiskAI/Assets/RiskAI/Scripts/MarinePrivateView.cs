using RiskAI.Core;
using UnityEngine;

namespace RiskAI
{
    /// <summary>Shared pirate presentation for the port pistol unit.</summary>
    public static class MarinePrivateView
    {
        public static void Apply(GameObject model,int team) => InfantryArt.Dress(model,UnitKind.MarinePrivate,team);
    }
}
