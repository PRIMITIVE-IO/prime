using System.Collections;
using Items;
using Links;
using UnityEngine;

namespace Function
{
    public class ValDeclGC : ExprListGC
    {
        public bool pub;
        public Polygon leg;


        // INIT Functions;
        public override void Build()
        {
            built = true;
            InitContGOs();
            Waypoint retWay = Items.Items.NewWaypoint(true, "VAR", true);
            AddWaypoint(retWay, Vector3.zero, "I");
            returnWP = retWay;
        }

        public override IEnumerator GraphicalSolve(params int[] values)
        {
            yield return null;
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            yield return null;
        }
    }
}