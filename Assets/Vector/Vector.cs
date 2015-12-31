using UnityEngine;
using System.Collections;
using System;

/* VECTOR is base class for DataVec and ArrayVec;
 * Extends from Monad;
*/

public class Vector : Monad {

    // Persistent Vars;
    public TypogenicText labelText;
    public Waypoint parentWay; // attach point for data or array;

    // State Vars;
    public bool selected = false;

    // Calibration Vars;
    public float exD = 1.5f; // spacing between points;
    public float smallR = Settings.tritD;
    public float bigR = Settings.tritD * 2f;

    // ACTION Functions;
    public override IEnumerator GraphicalError() {
        yield return null;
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

    public void Toggle(bool passExp, int passCD) {
        // expand/collapse if change;
        if (passExp != exp) {
            exp = passExp;
            if (parentWay) {
                parentWay.Explode(passExp, passCD);
                parentWay.StartCoroutine(parentWay.SetState(2, passCD));
            }

            if (exp) 
                StartCoroutine(Expand(passCD));
            else 
                StartCoroutine(Collapse(passCD));

        }
    }

    public void Select(bool passSelect) {
        Toggle(passSelect, Settings.countDown);
        selected = passSelect;
    }

    public virtual Vector Clone() {
        return this;
    }

    // ANIMATION Functions
    protected virtual IEnumerator Expand(int passCD) {
        //overwritten;
        yield return new WaitForFixedUpdate();
    }

    protected virtual IEnumerator Collapse(int passCD) {
        //overwritten;
        yield return new WaitForFixedUpdate();
    }
}
