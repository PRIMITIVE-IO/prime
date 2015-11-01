using UnityEngine;
using System.Collections;

/* VECTOR is base class for DataCont and ArrayCont;
*/

public class Vector : MonoBehaviour {

    // Persistent Vars;
    public TypogenicText labelText;
    public Waypoint parentWay; // attach point for data or array;

    // State Vars;
    public bool exp = false; // exploded or collapsed;
    public bool selected = false;
    public bool shown = true;

    // Calibration Vars;
    public float exD = 1.5f; // spacing between points;
    public float smallR = Settings.tritD;
    public float bigR = Settings.tritD * 2f;

    // Re-Action Vars;
    public Function resolveF;
    public Link resendL;
    public int resendCD;

    // ACTION Functions;
    public void Toggle(bool passExp, int passCD) {
        // expand/collapse if change;
        if (passExp != exp) {
            exp = passExp;
            if (parentWay) {
                parentWay.Explode(passExp, passCD);
                parentWay.StartCoroutine(parentWay.SetState(2, passCD));
            }

            if (exp) {
                StartCoroutine(Expand(passCD));
            }
            else {
                StartCoroutine(Collapse(passCD));
            }

        }
    }

    public void Select(bool passSelect) {
        Toggle(passSelect, Settings.countDown);
        selected = passSelect;
    }

    public virtual void Show(bool passShow) {
        shown = passShow;
        gameObject.SetActive(shown);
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
