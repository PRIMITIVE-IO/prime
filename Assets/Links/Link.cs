using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public abstract class Link : MonoBehaviour {
    //public enum Type { straight, circular }

    //public Type type = Type.straight;

    public Stack<Polygon> Clones = new Stack<Polygon>();

    protected Vector3 lastF;
    protected Vector3 lastT;

    public GameObject From;
    public GameObject To;

    protected List<Vector3> final = new List<Vector3>();

    // state vars;
    // 1 means color off
    // 2 means color on
    int state = 1;

    HashSet<IEnumerator> runningSS = new HashSet<IEnumerator>();

    // Calibration Vars;   
    protected float LW = .5f;
    Color[] colorList = new Color[3] { Settings.noColor, Settings.linkOffColor, Settings.onColor };

    //public override IEnumerator GraphicalSolve(SemanticController sem)
    //{
    //    yield return StartCoroutine(SendAB(true));
    //}

    //public override IEnumerator GraphicalReturn(SemanticController sem)
    //{
    //    yield return StartCoroutine(SendAB(false));
    //}

    // ACTION functions;
    public IEnumerator SendAB(bool forwards, int sendCD) {
        // send a var from start point to end point along waypoint path;
        //SmartClone();

        DataVec SendingVar = Items.NewData(1);
        SendingVar.transform.parent = transform;
       // SendingVar.StartCoroutine(SetState(2, 0));

        // StartCoroutine(SetState(2, Settings.countDown));

        // animate: start animation for send var and link;
        //List<Vector3> final = new List<Vector3>();
        //final.Add(From.transform.position);
        //final.Add(To.transform.position);



        Vector3[] lerpPts;
        for (int ii = 1; ii < sendCD; ii++) {

            if (forwards) {
                Clones.Peek().DrawLine(Clones.Peek().ListToArray(final), LW, false);
                lerpPts = Clones.Peek().LerpLine(Clones.Peek().ListToArray(final), (float)ii / sendCD, 0f);
            }
            else {
                final.Reverse();
                Clones.Peek().DrawLine(Clones.Peek().ListToArray(final), LW, false);
                lerpPts = Clones.Peek().LerpLine(Clones.Peek().ListToArray(final), (float)ii / sendCD, 0f);
                final.Reverse();
            }
            Clones.Peek().DrawLine(lerpPts, LW, false);


            SendingVar.transform.localPosition = lerpPts[0];
            yield return new WaitForFixedUpdate();
        }

        // on complete: var has reached end;			
        // give var to B waypoint and add to Var List to trigger next solve;
        //endWP.Show(true, true, false);
        //endWP.ReceiveVec(SendingVar, Settings.countDown);

        //SendingVar.StopAllCoroutines();
        Destroy(SendingVar.gameObject);
        //  clean;
        SmartDestroy();
    }

    public IEnumerator SetState(int passState, int passCD) {
        //state = passState;
        //if (state > 0)
        //{
        //    gameObject.SetActive(true);
        //}

        // animate;
        //if (passState == 2)
        //{
        //    state = 4;

        //    yield return StartCoroutine(Clones.Peek().SetColor(colorList[passState], passCD));

        //    state = 2;
        //}
        //else if (passState == 1)
        //{

        //    yield return StartCoroutine(Clones.Peek().SetColor(colorList[passState], passCD));
        //    SmartDestroy();

        //    state = 2;
        //}

        StartCoroutine(Clones.Peek().SetColor(colorList[passState], passCD));
        //startWP.StartCoroutine(startWP.SetState(state, passCD));
        //if (endWP.gameObject.activeInHierarchy)
        //    endWP.StartCoroutine(endWP.SetState(state, passCD));
        //for (int ii = passCD; ii >= 0; ii--) {
        //    yield return new WaitForFixedUpdate();
        //}
        // on complete;
        //if (state == 0)
        //{
        //     gameObject.SetActive(false);
        //}
        yield return null;
    }




    public void SmartClone() {
        GameObject cloneThang = Instantiate(Clones.Peek().gameObject);
        cloneThang.transform.parent = transform;
        cloneThang.transform.position = new Vector3(transform.position.x, transform.position.y + 10f, transform.position.z);
        cloneThang.transform.rotation = transform.rotation;

        Polygon l = cloneThang.GetComponent<Polygon>();

        //Vector3[] lol = new Vector3[2];
        //lol[0] = new Vector3(0, 0, 0);
        //lol[1] = new Vector3(0, 0, 0);
        //l.DrawLine(lol, LW, false);

        Clones.Push(l);
    }

    public void SmartDestroy() {
        if (Clones.Count > 1) {
            Polygon deleteMe = Clones.Pop();
            Destroy(deleteMe.gameObject);
        }
        else throw new System.Exception();
    }

    // Update functions;
    //public IEnumerator UpdateLink()
    public IEnumerator UpdateLinks() {
        //// accumulater for Update Requests;
        //if (update)
        //{
        //    yield break;
        //}
        //update = true;
        //Clones.i
        foreach (var clone in Clones)
            StartCoroutine(PerformUpdateLink(clone));

        //yield return new WaitForEndOfFrame();

        //UpdateLink();
        //update = false;
        yield return null;
    }

    IEnumerator PerformUpdateLink(Polygon on) {
        if (lastF != From.transform.position || lastT != To.transform.position) {
            //transform.position = From.transform.position;
            // transform.rotation = From.transform.rotation;
            Draw(on);

            lastF = new Vector3(From.transform.position.x, From.transform.position.y, From.transform.position.z);
            lastT = new Vector3(To.transform.position.x, To.transform.position.y, To.transform.position.z);
        }

        yield return null;
    }


    // REFERENCE functions;

    protected abstract void Draw(Polygon on);

    public abstract float GetLength();

    //void DrawStraightLine(Polygon on)
    //{
    //    List<Vector3> final = new List<Vector3>();
    //    final.Add(From.transform.position);
    //    final.Add(To.transform.position);

    //    on.DrawLine(on.ListToArray(final), LW, false);
    //}

    //void DrawArc(Polygon on)
    //{

    //}

    //void InsertCurves()
    //{
    //    int numCurv;
    //    Vector3[] tpCurve;
    //    int counter = 0;
    //    Vector3 pos1;
    //    Vector3 pos2;
    //    int ind1;
    //    foreach (Waypoint[] pair in curvePairs)
    //    {
    //        ind1 = waypoints.IndexOf(pair[0]);
    //        pos1 = offVectors[ind1];
    //        pos2 = offVectors[waypoints.IndexOf(pair[1])];
    //        numCurv = System.Convert.ToInt32(Vector3.Distance(pos1, pos2) / 5f);
    //        if (numCurv <= 1)
    //        {
    //            numCurv = 2;
    //        }
    //        tpCurve = ThreePtCurve(pos1, pos2, transform.InverseTransformPoint(pair[0].centObj.transform.position), numCurv);
    //        final.InsertRange(ind1 + counter + 1, tpCurve);
    //        counter += numCurv;
    //    }
    //}
    Vector3 Tangent(float R, Vector3 v1, Vector3 v2, Vector3 v3) {
        // calculate trig position of offset point in triangular corner;
        float d2 = Vector3.Distance(v1, v2);
        float d1 = Vector3.Distance(v2, v3);
        float d3 = Vector3.Distance(v1, v3);

        float ratC = (d1 * d1 + d2 * d2 - d3 * d3) / (2f * d1 * d2);
        float ratA = (d3 * d3 + d2 * d2 - d1 * d1) / (2f * d2 * d3);

        float lawCosC = Mathf.Acos(ratC);
        float lawCosA = Mathf.Acos(ratA);

        float biSectAlpha1 = Mathf.PI - lawCosC * .5f - lawCosA;

        float x1 = d2 * Mathf.Sin(lawCosC * .5f) / Mathf.Sin(biSectAlpha1);
        Vector3 biSect = Vector3.Lerp(v1, v3, x1 / d3);
        float N = d2 * Mathf.Sin(lawCosA) / Mathf.Sin(biSectAlpha1);

        float Rf = R / Mathf.Sin(lawCosC * .5f);

        if (Rf / N != Rf / N) {
            // result is NaN -> return original;
            //Debug.Log("ratC:"+ratC.ToString() + ",ratA:" + ratA.ToString());
            return v1;
        }

        return Lerp15(v2, biSect, Rf / N);
    }

    Vector3 Lerp15(Vector3 A, Vector3 B, float t) {
        // clamp offset to a factor of 15 outside of lerp;
        if (t > 15f) {
            return A;
        }
        return A + (B - A) * t;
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

    void InsertCurves() {
        //int numCurv;
        //Vector3[] tpCurve;
        //int counter = 0;
        //Vector3 pos1;
        //Vector3 pos2;
        //int ind1;
        //foreach (Waypoint[] pair in curvePairs)
        //{
        //    ind1 = waypoints.IndexOf(pair[0]);
        //    pos1 = offVectors[ind1];
        //    pos2 = offVectors[waypoints.IndexOf(pair[1])];
        //    numCurv = System.Convert.ToInt32(Vector3.Distance(pos1, pos2) / 5f);
        //    if (numCurv <= 1)
        //    {
        //        numCurv = 2;
        //    }
        //    tpCurve = ThreePtCurve(pos1, pos2, transform.InverseTransformPoint(pair[0].centObj.transform.position), numCurv);
        //    final.InsertRange(ind1 + counter + 1, tpCurve);
        //    counter += numCurv;
        //}

    }
}
