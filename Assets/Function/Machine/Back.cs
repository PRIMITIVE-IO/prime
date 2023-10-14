using System;
using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Function.Machine
{
    public class Back : MonoBehaviour {

        public List<Polygon> outlines = new();
        public List<Polygon> flatBases = new();
        public BoundingBox boundingBox;

        float LW = .5f * Settings.globalScale;
        float thick = .3f * Settings.globalScale;

        public void DrawBackCirc(GameObject container) {
            // draw circ and ring ();
            // circ;
            float inR = Settings.varD1 / 3f;
            GameObject circGO = Instantiate(Shapes.cylinder.gameObject);
            circGO.SetActive(true);
            circGO.transform.localScale = new Vector3(inR, thick, inR);
            Polygon circ = circGO.GetComponent<Polygon>();
            flatBases.Add(circ);
            circGO.transform.SetParent(container.transform);

            // ring;
            Polygon ring = Items.Items.NewPoly(false);
            ring.DrawRing(inR + LW, inR, 1f, thick);
            outlines.Add(ring);
            ring.transform.SetParent(container.transform, true);
        }

        public void DrawBackTwo(GameObject container) {
            // skeleton vars;
            float varD1 = Settings.varD1;
            float functW = varD1 / 3f;
            float y1 = -functW / Mathf.Sqrt(3f);
            float x1 = functW;
            float y2 = -varD1;

            // draw back and outline <=);
            Polygon outline = Items.Items.NewPoly(false);

            float prct = .5f;
            int side = Convert.ToInt16(36f * prct);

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
            outline.DrawLine(skinList, LW, true, 2);
            outlines.Add(outline);
            outline.transform.SetParent(container.transform, true);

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
            Polygon flatBase = Items.Items.NewPoly(false);
            flatBase.Extrude(skinList, flatBase.Delauny2D(skinList), thick, false);
            flatBases.Add(flatBase);
            flatBase.transform.localScale = new Vector3((Settings.varD1 - LW) / Settings.varD1, 0f, .9792f);
            flatBase.transform.SetParent(container.transform, true);

        }

        public void DrawCompBack(GameObject container) {
            float varD1 = 15f * Settings.globalScale;
            float x1 = varD1 * .5f * Mathf.Sqrt(2f);
            float y1 = -varD1 * .5f * Mathf.Sqrt(2f);
            float y2 = -varD1 * Mathf.Sqrt(2f);
            float x3 = x1 * 2f;

            float x2 = x1 * 1.4f;
            float y3 = y1 - 1.1f * (x2 - x1);
            float y4 = y2 - y3;

            // draw cube back and outline <>;
            Vector3[] skinCube = new Vector3[4];
            skinCube[0] = Vector3.zero;
            skinCube[1] = new Vector3(x1, 0f, y1);
            skinCube[2] = new Vector3(0f, 0f, y2);
            skinCube[3] = new Vector3(-x1, 0f, y1);
            int[] indList = new int[6] { 0, 1, 2, 0, 2, 3 };

            // draw cube outline;
            Polygon cubeOut = Items.Items.NewPoly(false);
            outlines.Add(cubeOut);
            cubeOut.DrawLine(skinCube, LW, true, 2);
            cubeOut.transform.SetParent(container.transform, true);

            // draw cube back;        
            Polygon cube = Items.Items.NewPoly(false);
            cube.Extrude(skinCube, indList, thick, false);
            flatBases.Add(cube);

            cube.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);
            cube.transform.SetParent(container.transform, true);

            // draw outer ( > < ) outline and back;
            float prct = .55f;
            float prct2 = 1f - prct;
            float rOff1 = 5f;
            float rOut = varD1 * .35f;
            int side = Convert.ToInt16(36f * prct);
            float alpha = 360f / side;

            Vector3[] skinR = new Vector3[3 + side];
            skinR[0] = new Vector3(x1, 0f, y1);
            skinR[1] = new Vector3(x2, 0f, y3);

            Polygon flatBaseOutline = Items.Items.NewPoly(false);
            outlines.Add(flatBaseOutline);
            for (int ii = side - 1; ii >= 0; ii--)
                skinR[1 + side - ii] = flatBaseOutline.VectArc(rOut, ii * alpha, prct, -rOff1, x3, y1);

            skinR[2 + side] = new Vector3(x2, 0f, y4);

            // draw L outline;
            flatBaseOutline.DrawLine(skinR, LW, true, 2);
            flatBaseOutline.transform.SetParent(container.transform, true);

            // draw L arrow;
            side = Convert.ToInt16(36f * prct);
            alpha = -360f / side;

            skinR = new Vector3[3 + side];
            skinR[0] = new Vector3(x1, 0f, y1);
            skinR[1] = new Vector3(x2, 0f, y3);
            skinR[2 + side] = new Vector3(x2, 0f, y4);
            for (int ii = side - 1; ii >= 0; ii--)
                skinR[1 + side - ii] = flatBaseOutline.VectArc(rOut, ii * alpha, prct2, -rOff1, x3, y1);

            Polygon flatBase = Items.Items.NewPoly(false);
            flatBases.Add(flatBase);
            flatBase.Extrude(skinR, flatBase.Delauny2D(skinR), thick, false);
            flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);
            flatBase.transform.SetParent(container.transform, true);

            // draw R outline;
            flatBaseOutline = Items.Items.NewPoly(false);
            outlines.Add(flatBaseOutline);

            prct = 1f - prct;
            side = Convert.ToInt16(36f * prct);
            alpha = 360f / side;

            Vector3[] skinL = new Vector3[3 + side];
            skinL[0] = new Vector3(-x1, 0f, y1);
            skinL[1] = new Vector3(-x2, 0f, y4);
            for (int ii = side - 1; ii >= 0; ii--)
                skinL[1 + side - ii] = flatBaseOutline.VectArc(rOut, ii * alpha, prct, rOff1 + 165f, -x3, y1);

            skinL[2 + side] = new Vector3(-x2, 0f, y3);

            // draw R outline;
            flatBaseOutline.DrawLine(skinL, LW, true, 2);
            flatBaseOutline.transform.SetParent(container.transform, true);

            // draw L arrow;
            prct = 1f - prct;
            side = Convert.ToInt16(36f * prct);
            alpha = -360f / side;

            skinL = new Vector3[3 + side];
            skinL[0] = new Vector3(-x1, 0f, y1);
            skinL[1] = new Vector3(-x2, 0f, y4);
            skinL[2 + side] = new Vector3(-x2, 0f, y3);
            for (int ii = side - 1; ii >= 0; ii--)
                skinL[1 + side - ii] = flatBaseOutline.VectArc(rOut, ii * alpha, prct2, rOff1 + 165f, -x3, y1);

            flatBase = Items.Items.NewPoly(false);
            flatBases.Add(flatBase);
            flatBase.Extrude(skinL, flatBase.Delauny2D(skinL), thick, false);
            flatBase.transform.localScale = new Vector3((y2 + LW) / y2, 1f, (y2 + LW) / y2);
            flatBase.transform.SetParent(container.transform, true);
        }

        public void DrawCallBack(GameObject container) {
            float varD1 = 7f * Settings.globalScale;
            float x1 = varD1 * .5f * Mathf.Sqrt(2f);
            float y1 = -varD1 * .5f * Mathf.Sqrt(2f);

            // draw tri back and outline <;
            Vector3[] skinTri = new Vector3[3];
            skinTri[0] = Vector3.zero;
            skinTri[1] = new Vector3(x1, 0f, y1);
            skinTri[2] = new Vector3(-x1, 0f, y1);
            int[] indList = new int[3] { 0, 1, 2 };

            // draw tri back;        
            Polygon tri = Items.Items.NewPoly(false);
            tri.Extrude(skinTri, indList, thick, false);
            flatBases.Add(tri);
            tri.transform.SetParent(container.transform, true);
            tri.transform.Translate(Vector3.back * varD1 * .6f);

            // draw tri outline;
            Polygon triOut = Items.Items.NewPoly(false);
            outlines.Add(triOut);
            triOut.DrawLine(skinTri, LW, true, 2);
            triOut.transform.SetParent(container.transform, true);
            triOut.transform.Translate(Vector3.back * varD1 * .6f);

        }

        public Bounds GetBounds() {
            // only get bounds once at Awake();
            // save orientation values;
            Quaternion curr = transform.rotation;
            transform.eulerAngles = Vector3.zero;

            // First find a center for bounds;
            Vector3 center = Vector3.zero;
            foreach (Polygon model in outlines)
                center += model.rend.bounds.center;
            center /= outlines.Count; //center is average center of children

            //calculate the bounds by creating a zero sized 'Bounds' at center; 
            Bounds bounds = new(center, Vector3.zero);

            foreach (Polygon model in outlines)
                bounds.Encapsulate(model.rend.bounds);

            // reset orientation;
            transform.rotation = curr;
            return bounds;
        }

    }
}
