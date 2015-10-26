using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class HoldingCont : Function {

    // INIT Functions;
    void Awake() {
        totalInp = 1;
        Waypoint retWay = Items.NewWaypoint(true, "VAR");
        AddWaypoint(retWay,new Vector3(0f, 0f, 0f), "I");
        returnWP = retWay;
    }

    public override void DrawBase() {
        
    }

    public override void DrawMachinery() {
        
    }

    // ACTION Functions;
    public override void Solve() {
        // do nothing;
        // only send var when asked;
    }

    // UPDATE;
    void Update() {
        if (returnLink){
            if (!returnLink.Blocked && varList.Count>0) {
                Return();
                returnLink = null;
            }
        }
    }
}
