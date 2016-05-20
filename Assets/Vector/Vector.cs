using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/* VECTOR is base class for DataVec and ArrayVec;
 * Extends from Monad;
*/

public class Vector : Monad {

    // Persistent Vars;
    //public Text labelText;
    public Waypoint parentWay; // attach point for data or array;

    // State Vars;
    public bool selected = false;

    // Calibration Vars;
    public float exD = 1.5f * Settings.globalScale; // spacing between points;
    public float smallR = Settings.tritD;
    public float bigR = 2f * Settings.globalScale;

    public void Build() {
        Waypoint attachWP = null;//monadList[parent].inputWPs[ind];
      //  if (monadList[parent].GetComponent<ExprListGC>())
       //     monadList[parent].GetComponent<ExprListGC>().varList.Add(this);

        if (attachWP.childFunct)
            attachWP.childFunct.AutoDestroy();

        if (GetComponent<ArrayVec>()) {
     //       monadList.Add(this);
            AttachTo(attachWP);
            //dataContScript.localHomePos = Vector3.zero; // array is inside WP so no need to adjust pos;
        }
        transform.localPosition = attachWP.transform.localPosition;
        localHomePos = attachWP.transform.localPosition;
    }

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
        //yield return new WaitForFixedUpdate();
        yield return null;
    }

    protected virtual IEnumerator Collapse(int passCD) {
        //overwritten;
        //  yield return new WaitForFixedUpdate();
        yield return null;
    }
}
