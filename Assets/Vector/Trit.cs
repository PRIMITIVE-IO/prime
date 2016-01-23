using UnityEngine;
using System.Collections;

/* TRIT is a memory unit of state 1, 0, or -1;
*/

public class Trit : MonoBehaviour {

    // Persistent Vars;
    public DataVec parent;
    public Renderer rend;

    // State Vars;
    public int state;
    public bool shown;
    public bool reset = false;

    // Calibration Vars;
    public Color[] colorList = new Color[4] { Settings.offColor, Settings.posColor, Settings.negColor, Settings.noColor };

    // INIT Functions;
    void Awake() {
        rend = GetComponent<Renderer>();
        transform.localScale = new Vector3(Settings.tritD, Settings.tritD * .03f, Settings.tritD);
        GetComponent<Collider>().enabled = false;
    }

    // ACTION Functions;
    public IEnumerator SetState(int passState, int passCD) {
        state = passState;

        // animate
        for (int ii = passCD; ii > 0; ii--) {
            Clerp(passState, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Clerp(state, 1f);

    }

    public void Show(bool passShown) {
        shown = passShown;
        gameObject.SetActive(shown);
        if (reset && shown) {
            StartCoroutine(SetState(state, 0));
            reset = false;
        }

    }

    public void SetData() {
        parent.dataArr[parent.tritArr.IndexOf(this)] = state;
        parent.UpdateLabel();
    }

    // ANIMATION FUNCTIONS;
    void Clerp(int passState, float passLerp) {
        int colInd = passState;
        if (passState == -1)
            colInd = 2;
        else if (passState == -2)
            colInd = 3;
        if (rend.material.HasProperty("_Color"))
            rend.material.color = Color.Lerp(rend.material.color, colorList[colInd], passLerp);
    }

}
