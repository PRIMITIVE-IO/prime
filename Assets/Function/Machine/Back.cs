using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

public class Back {

    public List<Polygon> outlines = new List<Polygon>();
    public List<Polygon> flatBases = new List<Polygon>();
    float LW = .5f * Settings.globalScale;
    float thick = .3f * Settings.globalScale;

    public void DrawBackCirc(bool baseF) {
        // draw circ and ring ();
        // circ;
        float inR = Settings.varD1 / 3f;
        GameObject circGO = GameObject.Instantiate(Shapes.cylinder.gameObject);
        circGO.SetActive(true);
        circGO.transform.localScale = new Vector3(inR, thick, inR);
        Polygon circ = circGO.GetComponent<Polygon>();
        flatBases.Add(circ);

        // ring;
        Polygon ring = Items.NewPoly(false);
        if (baseF)
            ring.DrawRing(inR + LW, inR, 1f, thick);
        else {
            Vector3[] ptCirc = new Vector3[36];
            for (int ii = 0; ii < 36; ii++)
                ptCirc[ii] = new Vector3(inR * Mathf.Sin(2f * ii * Mathf.PI / 36), 0f, inR * Mathf.Cos(2f * ii * Mathf.PI / 36));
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
        int side = System.Convert.ToInt16(36f * prct);

        Vector3[] skinList = new Vector3[5 + side];
        skinList[0] = Vector3.zero;
        skinList[1] = new Vector3(-x1, 0f, y1);
        skinList[2] = new Vector3(-x1, 0f, y2);

        float alpha = 360f / side;
        for (int ii = side - 1; ii >= 0; ii--)
            skinList[3 + side - 1 - ii] = outline.VectArc(x1, ii * alpha, prct, prct * .5f * 360f + alpha * .25f, 0f, y2);

        skinList[3 + side] = new Vector3(x1, 0f, y2);
        skinList[4 + side] = new Vector3(x1, 0f, y1);


        // draw outline;
        if (baseF)
            outline.DrawLine(skinList, LW, true, 2);
        else
            outline.DrawTube(skinList, LW * .5f, true);

        outlines.Add(outline);

        // draw back;
        skinList = new Vector3[5 + side];
        skinList[0] = Vector3.zero;
        skinList[1] = new Vector3(-x1, 0f, y1);
        skinList[2] = new Vector3(-x1, 0f, y2);

        alpha = -360f / side;
        for (int ii = side - 1; ii >= 0; ii--)
            skinList[3 + side - 1 - ii] = outline.VectArc(x1, ii * alpha, prct, prct * .5f * 360f + alpha * .25f, 0f, y2);

        skinList[3 + side] = new Vector3(x1, 0f, y2);
        skinList[4 + side] = new Vector3(x1, 0f, y1);
        Polygon flatBase = Items.NewPoly(false);
        flatBase.Extrude(skinList, flatBase.Delauny2D(skinList), thick, false);
        flatBases.Add(flatBase);
        flatBase.transform.localScale = new Vector3((Settings.varD1 - LW) / Settings.varD1, 0f, .9792f);

    }

    public void DrawCompBack(bool baseF) {
        float varD1 = 15f * Settings.globalScale;
        float x1 = varD1 * .5f * Mathf.Sqrt(2f);
        float y1 = -varD1 * .5f * Mathf.Sqrt(2f);
        float y2 = -varD1 * Mathf.Sqrt(2f);
        float x3 = x1 * 2f;

        float x2 = x1 * 1.4f;
        float y3 = y1 - (x2 - x1);
        float y4 = y2 - y3;

        // draw cube back and outline <>;
        Vector3[] skinCube = new Vector3[4];
        skinCube[0] = Vector3.zero;
        skinCube[1] = new Vector3(x1, 0f, y1);
        skinCube[2] = new Vector3(0f, 0f, y2);
        skinCube[3] = new Vector3(-x1, 0f, y1);
        int[] indList = new int[6] { 0, 1, 2, 0, 2, 3 };

        // draw cube outline;
        Polygon cubeOut = Items.NewPoly(false);
        outlines.Add(cubeOut);
        if (baseF)
            cubeOut.DrawLine(skinCube, LW, true, 2);
        else
            cubeOut.DrawTube(skinCube, LW * .5f, true);

        // draw cube back;        
        Polygon cube = Items.NewPoly(false);
        cube.Extrude(skinCube, indList, thick, false);
        flatBases.Add(cube);

        cube.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);

        // draw outer ( > < ) outline and back;
        float prct = .75f;
        int side = System.Convert.ToInt16(36f * prct);
        float alpha = 360f / (float)side;

        Vector3[] skinR = new Vector3[3 + side];
        skinR[0] = new Vector3(x1, 0f, y1);
        skinR[1] = new Vector3(x2, 0f, y3);

        Polygon flatBaseOutline = Items.NewPoly(false);
        outlines.Add(flatBaseOutline);
        for (int ii = side - 1; ii >= 0; ii--)
            skinR[1 + side - ii] = flatBaseOutline.VectArc(varD1 * .5f, ii * alpha, prct, -45f, x3, y1);

        skinR[2 + side] = new Vector3(x2, 0f, y4);

        // draw L outline;
        if (baseF)
            flatBaseOutline.DrawLine(skinR, LW, true, 2);
        else
            flatBaseOutline.DrawTube(skinR, LW * .5f, true);

        // draw L back;
        Polygon flatBase = Items.NewPoly(false);
        flatBases.Add(flatBase);
        flatBase.DrawRing(varD1 * .5f, varD1 * .5f - 2.5f * Settings.globalScale, 1f, thick);
        flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);

        // draw L arrow;
        prct = .25f;
        side = System.Convert.ToInt16(36f * prct);
        alpha = -360f / (float)side;

        skinR = new Vector3[3 + side];
        skinR[0] = new Vector3(x1, 0f, y1);
        skinR[1] = new Vector3(x2, 0f, y3);
        skinR[2 + side] = new Vector3(x2, 0f, y4);
        for (int ii = side - 1; ii >= 0; ii--)
            skinR[1 + side - ii] = flatBaseOutline.VectArc(varD1 * .5f, ii * alpha, prct, -45f, x3, y1);

        flatBase = Items.NewPoly(false);
        flatBases.Add(flatBase);
        flatBase.Extrude(skinR, flatBase.Delauny2D(skinR), thick, false);
        flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);

        // draw R outline;
        flatBaseOutline = Items.NewPoly(false);
        outlines.Add(flatBaseOutline);

        prct = .75f;
        side = System.Convert.ToInt16(36f * prct);
        alpha = 360f / (float)side;

        Vector3[] skinL = new Vector3[3 + side];
        skinL[0] = new Vector3(-x1, 0f, y1);
        skinL[1] = new Vector3(-x2, 0f, y4);
        for (int ii = side - 1; ii >= 0; ii--)
            skinL[1 + side - ii] = flatBaseOutline.VectArc(varD1 * .5f, ii * alpha, prct, 45f + 90f, -x3, y1);

        skinL[2 + side] = new Vector3(-x2, 0f, y3);

        // draw R outline;
        if (baseF)
            flatBaseOutline.DrawLine(skinL, LW, true, 2);
        else
            flatBaseOutline.DrawTube(skinL, LW * .5f, true);

        // draw R back;
        flatBase = Items.NewPoly(false);
        flatBases.Add(flatBase);
        flatBase.DrawRing(varD1 * .5f, varD1 * .5f - 2.5f * Settings.globalScale, 1f, thick);
        flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);

        // draw L arrow;
        prct = .25f;
        side = System.Convert.ToInt16(36f * prct);
        alpha = -360f / (float)side;

        skinL = new Vector3[3 + side];
        skinL[0] = new Vector3(-x1, 0f, y1);
        skinL[1] = new Vector3(-x2, 0f, y4);
        skinL[2 + side] = new Vector3(-x2, 0f, y3);
        for (int ii = side - 1; ii >= 0; ii--)
            skinL[1 + side - ii] = flatBaseOutline.VectArc(varD1 * .5f, ii * alpha, prct, 45f + 90f, -x3, y1);

        flatBase = Items.NewPoly(false);
        flatBases.Add(flatBase);
        flatBase.Extrude(skinL, flatBase.Delauny2D(skinL), thick, false);
        flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);
    }

    public void DrawCallBack(bool baseF) {
        // draw circ and ring ();
        // circ;
        float varD1 = 7f * Settings.globalScale;
        float x1 = varD1 * .5f * Mathf.Sqrt(2f);
        float y1 = -varD1 * .5f * Mathf.Sqrt(2f);

        // draw cube back and outline <>;
        Vector3[] skinCube = new Vector3[3];
        skinCube[0] = Vector3.zero;
        skinCube[1] = new Vector3(x1, 0f, y1);
        skinCube[2] = new Vector3(-x1, 0f, y1);
        int[] indList = new int[3] { 0, 1, 2 };

        // draw cube outline;
        Polygon cubeOut = Items.NewPoly(false);
        outlines.Add(cubeOut);
        if (baseF)
            cubeOut.DrawLine(skinCube, LW, true, 2);
        else
            cubeOut.DrawTube(skinCube, LW * .5f, true);

        // draw cube back;        
        Polygon cube = Items.NewPoly(false);
        cube.Extrude(skinCube, indList, thick, false);
        flatBases.Add(cube);


    }

}
