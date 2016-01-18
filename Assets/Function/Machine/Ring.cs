using UnityEngine;
using System.Collections;

public class Ring : Polygon {

    public DataVec dat;

    void Start() {
        DrawRing(Settings.varD1 / 3f, Settings.varD1 / 3f - .5f * Settings.globalScale, 1f);
    }

    public int Check(Trit passTrit) {
        if (passTrit.state == 1)
            StartCoroutine(Discharge(GetComponent<Renderer>(), 20));
        return passTrit.state;
    }


    // ANIMATION Functions;
    public IEnumerator Discharge(Renderer rend, int passCD) {
        rend.material.color = Settings.onColor;

        for (int ii = passCD; ii > 0; ii++) {
            Discharger(rend, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        Discharger(rend, 1f);

    }

    void Discharger(Renderer rend, float derp) {
        rend.material.color = Color.Lerp(rend.material.color, Settings.dimColor, derp);
    }

}
