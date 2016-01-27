using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Polygon : MonoBehaviour {

    public MeshFilter meshFilter;
    public MeshCollider meshCollider;
    public Renderer rend;

    float numSegIn360 = 90f;
    public float curPrct;
    public float curR;

    // DRAW Functions;
    public void DrawCirc(float R, float prct) {
        int side = System.Convert.ToInt16(numSegIn360 * prct);
        Vector3[] skinList = new Vector3[side + 1];
        int[] indList = new int[side * 3];

        skinList[0] = Vector3.zero;

        int count = 1;
        int[] insInd;
        for (int ii = side - 1; ii >= 0; ii--) {
            skinList[count] = VectArc(R, ii * 360f / side, prct, 0f, 0f, 0f);
            insInd = new int[3] { 0, count + 1, count };
            insInd.CopyTo(indList, (count - 1) * 3);
            count++;
        }
        indList[indList.Length - 2] = 1;

        Draw3DPoly(skinList, indList);
    }

    public void DrawRing(float R1, float R2, float prct) {
        prct = Mathf.Abs(prct);
        int side = System.Convert.ToInt16(numSegIn360 * prct * 10f);

        Vector3[] skinList = new Vector3[side * 2];
        int[] indList = new int[side * 6];
        int count = 0;
        int[] insInd;

        for (int ii = side - 1; ii >= 0; ii--) {
            skinList[count] = VectArc(R1, ii * 360f / side, prct, 0f, 0f, 0f);
            skinList[count + 1] = VectArc(R2, ii * 360f / side, prct, 0f, 0f, 0f);

            insInd = new int[3] { count, count + 1, count + 2 };
            insInd.CopyTo(indList, count * 3);

            insInd = new int[3] { count + 1, count + 3, count + 2 };
            insInd.CopyTo(indList, count * 3 + 3);

            count += 2;
        }

        if (prct == 1f) {
            indList[indList.Length - 1] = 0;
            indList[indList.Length - 2] = 1;

            indList[indList.Length - 4] = 0;
        }
        else if (indList.Length > 6) {
            int[] truncList = new int[indList.Length - 6];
            for (int zz = 0; zz < truncList.Length; zz++)
                truncList[zz] = indList[zz];

            indList = truncList;
        }

        Draw3DPoly(skinList, indList);
    }

    public void DrawLine(Vector3[] points, float LW, bool closed) {
        int skinLen = points.Length * 4 - 4;
        int indLen = (points.Length - 1) * 6 + (points.Length - 2) * 3;
        if (closed) {
            skinLen += 4;
            indLen += 12;
        }

        Vector3[] skinList = new Vector3[skinLen];
        int[] indList = new int[indLen];

        Vector3 currPt;
        Vector3 prevPt;
        Vector3 nextPt;
        Vector3 vec1;
        Vector3 vec2;
        float alpha;
        float x;

        int startInd = 1;
        if (closed)
            startInd = 0;

        Vector3 backPt;
        Vector3 fwdPt = GetPrev(startInd, points);

        int prevIndices = 0;
        int[] insInd;
        int modder = 0;
        float d;
        for (int ii = startInd; ii < points.Length; ii++) {
            prevPt = GetPrev(ii, points);
            currPt = points[ii];
            nextPt = GetNext(ii, points);

            // determine offset based on angle at joint;
            vec1 = currPt - prevPt;
            vec2 = nextPt - currPt;
            alpha = Vector3.Angle(vec1, vec2) * .5f;
            x = LW * .5f * Mathf.Atan(alpha * Mathf.PI / 180f);
            d = Vector3.Distance(prevPt, currPt);
            backPt = Vector3.Lerp(prevPt, currPt, 1f - x / d);

            // add Line;    
            Line(fwdPt, backPt, LW).CopyTo(skinList, (ii - startInd) * 4);

            // set forward for next iteration;
            fwdPt = Vector3.Lerp(currPt, nextPt, x / Vector3.Distance(currPt, nextPt));

            // Tri 1;
            insInd = new int[3] { 0 + prevIndices, 2 + prevIndices, 3 + prevIndices };
            insInd.CopyTo(indList, (ii - startInd) * 9 + modder);

            // Tri 2;
            insInd = new int[3] { 0 + prevIndices, 3 + prevIndices, 1 + prevIndices };
            insInd.CopyTo(indList, (ii - startInd) * 9 + 3 + modder);

            // Joint;
            if (prevIndices >= 4) {
                if (alpha <= 0)
                    insInd = new int[3] { 0 + prevIndices, -2 + prevIndices, 1 + prevIndices };
                else
                    insInd = new int[3] { 0 + prevIndices, 1 + prevIndices, -1 + prevIndices };
                insInd.CopyTo(indList, (ii - startInd) * 9 + 6 + modder);
            }
            prevIndices += 4;
            modder = -3;
        }

        if (indList.Length >= 6 && skinList.Length >= 4)
            Draw3DPoly(skinList, indList);

    }

    public void DrawRect(float w, float h) {
        Vector3[] skinList = new Vector3[4];

        skinList[0] = new Vector3(-w * .5f, 0f, h * .5f);
        skinList[1] = new Vector3(w * .5f, 0f, h * .5f);
        skinList[2] = new Vector3(w * .5f, 0f, -h * .5f);
        skinList[3] = new Vector3(-w * .5f, 0f, -h * .5f);

        int[] indList = new int[6] { 0, 1, 2, 0, 2, 3 };

        Draw3DPoly(skinList, indList);
    }

    Vector3 GetPrev(int ind, Vector3[] passV) {
        if (ind == 0)
            return passV[passV.Length - 1];
        return passV[ind - 1];
    }

    Vector3 GetNext(int ind, Vector3[] passV) {
        if (ind == passV.Length - 1)
            return passV[0];
        return passV[ind + 1];
    }

    public void DrawTube(Vector3[] points, float R, bool closed) {
        int ringCount = 18;

        Vector3[] skinList = new Vector3[2 * ringCount * points.Length];
        int[] indList = new int[2 * ringCount * points.Length * 3];

        Vector3 currPt;
        Vector3 prevPt;
        Vector3 nextPt = Vector3.zero;
        Vector3 vec1;
        Vector3 vec2;
        float alpha;
        float x = 0f;
        Vector3 backPt;
        Vector3 fwdPt = points[0];
        int prevIndices = 0;
        int[] insInd;
        for (int ii = 1; ii < points.Length; ii++) {
            prevPt = points[ii - 1];
            currPt = points[ii];
            vec1 = currPt - prevPt;

            if (ii + 1 < points.Length) {
                nextPt = points[ii + 1];
                vec2 = nextPt - currPt;
                alpha = Vector3.Angle(vec1, vec2) * .5f;
                x = R * Mathf.Atan(alpha * Mathf.PI / 180f);
                backPt = Vector3.Lerp(prevPt, currPt, 1f - x / Vector3.Distance(prevPt, currPt));
            }
            else
                backPt = currPt;

            // add tube;
            Tube(fwdPt, backPt, R).CopyTo(skinList, (ii - 1) * ringCount * 2);
            fwdPt = Vector3.Lerp(currPt, nextPt, x / Vector3.Distance(currPt, nextPt));

            for (int aa = 0; aa < ringCount - 1; aa++) {
                // Stripe Tri 1;
                insInd = new int[3] { aa + prevIndices, aa + ringCount + prevIndices, aa + 1 + prevIndices };
                insInd.CopyTo(indList, (ii - 1) * ringCount * 6 + aa * 6);

                // Stripe Tri 2;
                insInd = new int[3] { aa + 1 + prevIndices, aa + ringCount + prevIndices, aa + ringCount + 1 + prevIndices };
                insInd.CopyTo(indList, (ii - 1) * ringCount * 6 + aa * 6 + 3);
            }

            // Stripe Tri 1;
            insInd = new int[3] { ringCount - 1 + prevIndices, ringCount * 2 - 1 + prevIndices, 0 + prevIndices };
            insInd.CopyTo(indList, (ii - 1) * ringCount * 6 + (ringCount - 1) * 6);

            // Stripe Tri 2;
            insInd = new int[3] { 0 + prevIndices, ringCount * 2 - 1 + prevIndices, ringCount + prevIndices };
            insInd.CopyTo(indList, (ii - 1) * ringCount * 6 + (ringCount - 1) * 6 + 3);

            prevIndices += ringCount * 2;
        }

        if (indList.Length >= ringCount * 2)
            Draw3DPoly(skinList, indList);
    }

    public void Draw3DPoly(Vector3[] vertices, int[] indices) {
        // Retrieve the mesh
        Mesh msh = meshFilter.mesh;

        msh.triangles = null;
        msh.vertices = vertices;
        msh.triangles = indices;
        msh.RecalculateNormals();
        msh.RecalculateBounds();

        // Set up game object with mesh;
        meshFilter.mesh = msh;
        //meshCollider.sharedMesh = msh;

    }

    // REFERENCE Functions;
    public int[] Delauny2D(Vector3[] vertex) {
        // Create Vector2 vertices
        Vector2[] vertices2D = new Vector2[vertex.Length];
        int count = 0;
        foreach (Vector3 vec in vertex) {
            vertices2D[count] = new Vector2(vec.x, vec.z);
            count++;
        }

        // Use the Delauny triangulator to get indices for creating triangles
        Triangulator tr = new Triangulator();
        return tr.Triangulate(vertices2D);
    }

    public Vector3[] LerpLine(Vector3[] points, float frLerp, float bkLerp) {
        float totalD = 0f;
        for (int jj = 0; jj < points.Length - 1; jj++)
            totalD += Vector3.Distance(points[jj], points[jj + 1]);

        float frFrac = totalD * frLerp;
        float bkFrac = totalD * bkLerp;
        float d;

        Vector3 currPt;
        Vector3 prevPt;

        int frInd = 0;
        int bkInd = points.Length - 1;
        Vector3 frPt = points[frInd];
        Vector3 bkPt = points[bkInd];

        // find front and back indices / create lerp pts when necessary;
        for (int ii = 1; ii < points.Length; ii++) {
            prevPt = points[ii - 1];
            currPt = points[ii];

            d = Vector3.Distance(prevPt, currPt);

            if (d > frFrac && frFrac > 0) {
                // new front point / lerp between pts;
                frPt = Vector3.Lerp(prevPt, currPt, frFrac / d);
                frInd = ii - 1;
            }

            if (d > totalD - bkFrac && totalD - bkFrac > 0) {
                // new bk point found / lerp between pts;
                bkPt = Vector3.Lerp(prevPt, currPt, (totalD - bkFrac) / d);
                bkInd = ii;
            }

            totalD -= d;
            frFrac -= d;
        }

        Vector3[] retPts = new Vector3[bkInd - frInd + 1];
        retPts[0] = frPt;
        retPts[retPts.Length - 1] = bkPt;

        int count = 1;
        for (int jj = frInd + 1; jj < bkInd; jj++) {
            retPts[count] = points[jj];
            count++;
        }

        return retPts;
    }

    protected Vector3[] GlobalToLocal(Transform local, Vector3[] points) {
        Vector3[] localPts = new Vector3[points.Length];
        for (int ii = 0; ii < points.Length; ii++)
            localPts[ii] = local.InverseTransformPoint(points[ii]);

        return localPts;
    }

    public Vector3[] ListToArray(List<Vector3> passList) {
        Vector3[] retArr = new Vector3[passList.Count];
        for (int j = 0; j < retArr.Length; j++)
            retArr[j] = passList[j];
        return retArr;
    }

    public Vector3 VectArc(float R, float alpha, float prct, float offSet, float cX, float cZ) {
        return new Vector3(R * Mathf.Sin(alpha * prct * Mathf.PI / 180f + offSet * Mathf.PI / 180f) + cX, 0f, R * Mathf.Cos(alpha * prct * Mathf.PI / 180f + offSet * Mathf.PI / 180f) + cZ);
    }

    protected Vector3[] Line(Vector3 ptA, Vector3 ptB, float LW) {
        Vector3[] points = new Vector3[4];
        Vector3 addPt;
        Vector3 normal = ptB - ptA;
        Vector3.Normalize(normal);
        Vector3 cross = Vector3.up; //.Cross(ptA, ptB);

        addPt = Vector3.Normalize(Quaternion.AngleAxis(-90f, cross) * normal);
        addPt *= LW * .5f;
        addPt += ptA;
        points[0] = addPt;

        addPt = Vector3.Normalize(Quaternion.AngleAxis(90f, cross) * normal);
        addPt *= LW * .5f;
        addPt += ptA;
        points[1] = addPt;

        addPt = Vector3.Normalize(Quaternion.AngleAxis(-90f, cross) * normal);
        addPt *= LW * .5f;
        addPt += ptB;
        points[2] = addPt;

        addPt = Vector3.Normalize(Quaternion.AngleAxis(90f, cross) * normal);
        addPt *= LW * .5f;
        addPt += ptB;
        points[3] = addPt;

        return points;
    }

    protected Vector3[] Tube(Vector3 ptA, Vector3 ptB, float R) {
        int ringCount = 18;
        Vector3[] points = new Vector3[ringCount * 2];
        Vector3[] ring1 = new Vector3[ringCount];
        Vector3[] ring2 = new Vector3[ringCount];

        Vector3 addPt;
        Vector3 normal = ptB - ptA;
        Vector3 cross = Vector3.Cross(ptA, ptB);
        Vector3 seed = R * Vector3.Normalize(Quaternion.AngleAxis(90f, cross) * normal);
        float beta = 0f;
        for (int jj = 0; jj < ringCount; jj++) {
            addPt = Quaternion.AngleAxis(beta, normal) * seed;
            addPt += ptA;
            ring1[jj] = addPt;
            addPt = addPt - ptA + ptB;
            ring2[jj] = addPt;

            beta = jj * 360f / ringCount;
        }

        ring1.CopyTo(points, 0);
        ring2.CopyTo(points, ringCount);

        return points;
    }

    // ACTION Functions;
    public IEnumerator SetColor(Color passColor, int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Colorer(passColor, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Colorer(passColor, 1f);
        if (passColor.a == 0f)
            gameObject.SetActive(false);
    }

    void Colorer(Color passColor, float lerp) {
        rend.material.color = Color.Lerp(rend.material.color, passColor, lerp);
    }

}