using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class Back {

    public List<Polygon> outlines = new List<Polygon>();
    public List<Polygon> flatBases = new List<Polygon>();
    float LW = .5f;

    public void DrawBackCirc(bool baseF) {
        // draw circ and ring ();
        // circ;
        float inR = Settings.varD1 / 3f;
        Polygon circ = Items.NewPoly(true);
        circ.DrawCirc(inR, 1f);
        flatBases.Add(circ);

        // ring;
        Polygon ring = Items.NewPoly(false);
        if (baseF) {
            ring.DrawRing(inR + LW, inR, 1f);
        }
        else {
            Vector3[] ptCirc = new Vector3[36];
            for (int ii = 0; ii < 36; ii++) {
                ptCirc[ii] = new Vector3(inR * Mathf.Sin(2f * ii * Mathf.PI / 36), 0f, inR * Mathf.Cos(2f * ii * Mathf.PI / 36));
            }
            ring.DrawTube(ptCirc, LW * .5f, true);
        }
        outlines.Add(ring);
    }

    public void DrawBackTwo(bool baseF) {
        // skeleton vars;
        float varD1 = Settings.varD1;
        float functW = varD1 / 3f;
        float y1 = -functW / Mathf.Sqrt(3f);
        float x1 = functW;
        float y2 = -varD1;

        // draw back and outline <=);
        Polygon outline = Items.NewPoly(false);

        float prct = .5f;
        int side = (int)(36 * prct);

        Vector3[] skinList = new Vector3[5 + side];
        skinList[0] = Vector3.zero;
        skinList[1] = new Vector3(-x1, 0f, y1);
        skinList[2] = new Vector3(-x1, 0f, y2);

        for (int ii = side - 1; ii >= 0; ii--) {
            skinList[3 + side - 1 - ii] = outline.VectArc(x1, ii * 360f / side, prct, prct * .5f * 360f + 360f / side * .5f * .5f, 0f, y2);
        }

        skinList[3 + side] = new Vector3(x1, 0f, y2);
        skinList[4 + side] = new Vector3(x1, 0f, y1);

        // draw outline;
        if (baseF) {
            outline.DrawLine(skinList, LW, true);
        }
        else {
            outline.DrawTube(skinList, LW * .5f, true);
        }

        outlines.Add(outline);

        // draw back;
        Polygon flatBase = Items.NewPoly(true);
        flatBase.Draw3DPoly(skinList, flatBase.Delauny2D(skinList));
        flatBases.Add(flatBase);

    }


}
