using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class HoldFunct : Function {

    // INIT Functions;
    void Awake() {
        totalInp = 1;
        Waypoint retWay = Items.NewWaypoint(true, "VAR");
        AddWaypoint(retWay,Vector3.zero, "I");
        returnWP = retWay;
    }

    public override void DrawBase() {
        
    }

    public override void DrawMachinery() {
        
    }

    public override IEnumerator GraphicalSolve(SemanticController source)
    {
        yield return null;
    }
    public override IEnumerator GraphicalReturn(SemanticController source)
    {
        yield return null;
    }
}
