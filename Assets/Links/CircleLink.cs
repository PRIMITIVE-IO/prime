using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;


public class CircleLink : Link {
    public Vector3 center;

    protected override void Draw(Polygon on) {
        final.Clear();
        //int numCurv = System.Convert.ToInt32(Vector3.Distance(From.transform.position, To.transform.position) / 5f);

        //Vector3[] tpc = ThreePtCurve(From.transform.position, To.transform.position, center, numCurv);
        Vector3[] tpc = CircleCurve(From.transform.position, To.transform.position, center);
        final.InsertRange(0, tpc);

        on.DrawLine(on.ListToArray(final), LW, false);
    }

    public override float GetLength() {
        float r = Vector3.Distance(From.transform.position, center);

        Vector3 realA = center - From.transform.position;
        Vector3 realB = center - To.transform.position;
        float theta = Vector3.Angle(realA, realB) * Mathf.PI / 180f;

        return r * theta;
    }

    Vector3[] CircleCurve(Vector3 start, Vector3 end, Vector3 center) {
        int numCurv = Convert.ToInt32(Vector3.Distance(start, end) / 5f);
        if (numCurv <= 1) {
            numCurv = 2;
        }
        Vector3[] curve = new Vector3[numCurv];

        Vector3 realA = (start.z > end.z) ? start - center : end - center;
        Vector3 realB = (start.z > end.z) ? end - center : start - center;

        float r = realA.magnitude;

        float angleIncrement = Vector3.Angle(start, end) * Mathf.PI / 180 / numCurv;

        float alpha = 0f;

        float startAngle = Mathf.Acos(realA.x / r);

        for (int i = 0; i < numCurv; ++i) {
            if (center.z < 0)
                curve[i] = new Vector3(center.x + r * Mathf.Cos(startAngle + alpha), center.y, center.z + r * Mathf.Sin(startAngle + alpha));
            else
                curve[i] = new Vector3(center.x + r * Mathf.Cos(startAngle + alpha), center.y, center.z - r * Mathf.Sin(startAngle + alpha));

            alpha += angleIncrement;
        }
        if (start.z > end.z)
            return curve;
        else {
            Vector3[] curveCP = new Vector3[numCurv];
            for (int i = 0; i < numCurv; ++i)
                curveCP[i] = curve[numCurv - 1 - i];
            return curveCP;
        }
    }

    Vector3[] ThreePtCurve(Vector3 start, Vector3 end, Vector3 center, int numCurv) {

        Vector3[] curve = new Vector3[numCurv];
        float d1 = Vector3.Distance(start, center);
        float d2 = Vector3.Distance(end, center);
        float rad = Mathf.Max(d1, d2);

        float endAlpha = Mathf.Asin((end.x - center.x) / rad);
        float alpha = Mathf.Asin((start.x - center.x) / rad);

        float inc = (endAlpha - alpha) / (float)numCurv;
        if (d1 >= d2) {
            alpha += inc;
        }
        Vector3 pt;
        for (int ii = 0; ii < numCurv; ii++) {
            if (center.z > 0) {
                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z - rad * Mathf.Cos(alpha));
            }
            else {
                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z + rad * Mathf.Cos(alpha));
            }
            alpha += inc;
            curve[ii] = pt;
        }

        return curve;
    }
}

