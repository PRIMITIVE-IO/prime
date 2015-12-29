using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class HoldFunct : Function {

    public bool pub;
    public Polygon leg;

    // INIT Functions;
    protected new void Awake() {
        totalInp = 1;
        Waypoint retWay = Items.NewWaypoint(true, "VAR");
        AddWaypoint(retWay, Vector3.zero, "I");
        returnWP = retWay;
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        yield return null;
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        yield return null;
    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }
}
