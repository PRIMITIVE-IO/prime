using System;
using UnityEngine;


public class CircleLink : Link {

    public OBJ center;
    public LinkGroup myUpdateLG;
    public bool tailOut = true;

    protected override void Draw(Polygon on) {
        final = ThreePtCurve(transform.InverseTransformPoint(From.transform.position), transform.InverseTransformPoint(To.transform.position), transform.InverseTransformPoint(center.transform.position));
        on.DrawLine(final, LW, false);
    }

    public override float GetLength() {
        Vector3 startV = From.transform.position;
        Vector3 endV = To.transform.position;
        Vector3 centV = center.transform.position;

        float d1 = Vector3.Distance(startV, centV);
        float d2 = Vector3.Distance(endV, centV);
        float d3 = Vector3.Distance(startV, endV);
        float rad = Mathf.Max(d1, d2);

        if (d1 < d2) {
            Vector3 temp = startV;
            startV = endV;

            endV = Lerp(centV, temp, rad / d1);
        }


        float A = Mathf.Acos(1f - (d3 * d3) / (2f * rad * rad));
        float C = Mathf.PI * rad * 2f;
        return (C * A) / (2f * Mathf.PI);
    }

    Vector3[] ThreePtCurve(Vector3 start, Vector3 end, Vector3 center) {
        int numCurv = Convert.ToInt32(GetLength() / 3f);
        if (numCurv <= 1)
            numCurv = 2;

        Vector3[] curve = new Vector3[numCurv + 1];
        float d1 = Vector3.Distance(start, center);
        float d2 = Vector3.Distance(end, center);
        float rad = Mathf.Max(d1, d2);
        if (!tailOut)
            rad = Mathf.Min(d1, d2);

        float endAlpha = Mathf.Atan2((end.x - center.x), (end.z - center.z));
        float alpha = Mathf.Atan2((start.x - center.x), (start.z - center.z));

        float inc = (endAlpha - alpha) / (float)(numCurv - 1);

        curve[0] = start;
        if (d1 >= d2)
            alpha += inc;

        Vector3 pt;
        for (int ii = 1; ii < numCurv; ii++) {
            pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z + rad * Mathf.Cos(alpha));
            alpha += inc;
            curve[ii] = pt;
        }

        curve[curve.Length - 1] = end;
        return curve;
    }

    Vector3 Lerp(Vector3 A, Vector3 B, float t) {
        return A + (B - A) * t;
    }

    protected override void PerformUpdateLink(Polygon on, bool ovrRide) {
        if (ovrRide || on.gameObject.activeInHierarchy && (lastF != From.transform.position || lastT != To.transform.position)) {
            transform.position = center.transform.position;
            transform.rotation = center.transform.rotation;

            Draw(on);

            lastF = From.transform.position;
            lastT = To.transform.position;
        }

        if (myUpdateLG)
            myUpdateLG.UpdateRouteEnd();
    }

}

