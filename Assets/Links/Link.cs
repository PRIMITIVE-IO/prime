using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public abstract class Link : MonoBehaviour {
    //public enum Type { straight, circular }

    //public Type type = Type.straight;

    public Stack<Polygon> Clones = new Stack<Polygon>();
    public bool multi = false;
    public bool shown;
    public List<LinkGroup> myLGs = new List<LinkGroup>();
    public List<int> instanceIDs = new List<int>();

    protected Vector3 lastF;
    protected Vector3 lastT;

    public Waypoint From;
    public Waypoint To;

    protected bool update = false;
    protected bool ovrRide = false;
    public bool reset = false;

    protected Vector3[] final;

    // state vars;
    // 1 means color off
    // 2 means color on
    public int state = 1;

    //  HashSet<IEnumerator> runningSS = new HashSet<IEnumerator>();

    // Calibration Vars;   
    protected float LW = .5f * Settings.globalScale;
    protected float stackD = 1f * Settings.globalScale;

    public Color[] colorList = new Color[5] { Settings.noColor, Settings.linkOffColor, Settings.onColor, Settings.dimColor2, Settings.errorColor };

    // ACTION functions;
    public IEnumerator SendAB(bool forwards, int sendCD, int dataValue) {
        // send a var from start point to end point along waypoint path;
        //SmartClone();

        DataVec SendingVar = Items.NewData(new GameObject(), dataValue);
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
                Clones.Peek().DrawLine(final, LW, false);
                lerpPts = Clones.Peek().LerpLine(final, (float)ii / sendCD, 0f);
            }
            else {
                final = Reverse(final);
                Clones.Peek().DrawLine(final, LW, false);
                lerpPts = Clones.Peek().LerpLine(final, (float)ii / sendCD, 0f);
                final = Reverse(final);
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

    protected Vector3[] Reverse(Vector3[] pass) {
        Vector3[] ret = new Vector3[pass.Length];
        for (int ii = 0; ii < pass.Length; ii++) {
            ret[ii] = pass[pass.Length - 1 - ii];
        }

        return ret;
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

        Clones.Peek().StartCoroutine(Clones.Peek().SetColor(colorList[passState], passCD));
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
        cloneThang.transform.position = new Vector3(transform.position.x, transform.position.y + stackD, transform.position.z);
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

    public void Show(bool passShown) {
        shown = passShown;
        gameObject.SetActive(shown);
        if (!shown) {
            update = false;
            ovrRide = false;
        }
        else if (reset) {
            StartCoroutine(SetState(state, 0));
            reset = false;
        }
    }

    public void AddToLinkG(LinkGroup passLG, bool thin) {
        myLGs.Add(passLG);
        instanceIDs.Add(passLG.GetInstanceID());
        Show(true);
        if (myLGs.Count > 1 && !thin) {
            LW = 1.2f * Settings.globalScale;
            UpdateLink(true);
        }
    }

    public void RemoveFromLinkG(LinkGroup passLG) {
        int ind = instanceIDs.IndexOf(passLG.GetInstanceID());
        instanceIDs.RemoveAt(ind);
        myLGs.RemoveAt(ind);
        if (myLGs.Count == 0)
            Show(false);
        if (myLGs.Count == 1) {
            LW = .5f * Settings.globalScale;
            UpdateLink(true);
        }
    }

    // Memsort Functions;
    public void RemoveLGsInboundFrom(Link passLink) {
        LinkGroup tempLG;
        for (int jj = 0; jj < myLGs.Count; jj++) {
            tempLG = myLGs[jj];
            if (passLink.myLGs.Contains(tempLG)) {
                tempLG.RemoveLink(this);
                jj--;
            }
        }
    }

    bool CompareWPtoList(Waypoint passWP, Waypoint[] passList) {
        foreach (Waypoint wp in passList)
            if (passWP == wp)
                return true;
        return false;
    }

    bool LGisCW(Waypoint start, Waypoint term) {
        if (start.parentMem.memCondWPs.IndexOf(start) > term.parentMem.memCondWPs.IndexOf(term))
            return true;

        return false;
    }

    Waypoint LGpoint(Membrane passMem, LinkGroup lG, bool start) {
        if (start) {
            foreach (Waypoint wp in lG.startWPs)
                if (passMem.memCondWPs.Contains(wp))
                    return wp;
        }
        else {
            foreach (Waypoint wp in lG.termWPs) {
                if (passMem.memCondWPs.Contains(wp))
                    return wp;
            }
        }

        // Debug.Log("From: " + From.name.ToString());
        // Debug.Log("lG:" + lG.name.ToString());

        return null;
    }

    public void SwapLinkGs(Link passLink, Link prevLink) {
        // swap all link groups asc. with myLGs;
        if (myLGs.Count == 0 && passLink.myLGs.Count == 0) {
            if (prevLink) {
                if (prevLink.myLGs.Count == 0)
                    return;
            }
            else
                return;
        }

        // LinkGroups that are shared by both links;
        List<int> sharedLGs = new List<int>();
        foreach (int instance in instanceIDs)
            if (passLink.instanceIDs.Contains(instance))
                sharedLGs.Add(instance);

        // LinkGroups that are exclusive to this;
        List<int> ex0 = new List<int>();
        foreach (int instance in instanceIDs)
            if (!passLink.instanceIDs.Contains(instance))
                ex0.Add(instance);

        // LinkGroups that eare exclusive to passLink;
        List<int> ex1 = new List<int>();
        foreach (int instance in passLink.instanceIDs)
            if (!instanceIDs.Contains(instance))
                ex1.Add(instance);

        // special condition where neither have the LG but passLink will need to add it;
        List<int> prevLGs = new List<int>();
        LinkGroup tempLG;
        if (prevLink) {
            foreach (int instance in prevLink.instanceIDs) {
                tempLG = prevLink.myLGs[prevLink.instanceIDs.IndexOf(instance)].GetComponent<LinkGroup>();
                if (LGpoint(From.parentMem, tempLG, false) == From)
                    if (!LGisCW(LGpoint(From.parentMem, tempLG, true), LGpoint(From.parentMem, tempLG, false)))
                        prevLGs.Add(instance);

                if (LGpoint(From.parentMem, tempLG, true) == From)
                    if (LGisCW(LGpoint(From.parentMem, tempLG, true), LGpoint(From.parentMem, tempLG, false)))
                        prevLGs.Add(instance);
            }
        }

        // move through shared LGs;
        foreach (int instance in sharedLGs) {
            tempLG = myLGs[instanceIDs.IndexOf(instance)].GetComponent<LinkGroup>();
            if (!CompareWPtoList(From, tempLG.termWPs) && !CompareWPtoList(From, tempLG.startWPs)) {
                // Full Swap;
                // Remove from 1;
                //       if (From.name == "O-RBypass:exp")
                //           Debug.Log("Instance:" + instance.ToString() + ", LG:" + tempLG.GetInstanceID().ToString());
                tempLG.routeSeq.Remove(passLink.From);
                tempLG.links.Remove(passLink);
                if (LGisCW(LGpoint(From.parentMem, tempLG, true), LGpoint(From.parentMem, tempLG, false))) {
                    // reinsert 1 at from + 1;
                    tempLG.routeSeq.Insert(tempLG.routeSeq.IndexOf(From) + 1, passLink.From);
                    tempLG.links.Insert(tempLG.links.IndexOf(this) + 1, passLink);
                }
                else {
                    // reinsert 1 at from;
                    tempLG.routeSeq.Insert(tempLG.routeSeq.IndexOf(From), passLink.From);
                    tempLG.links.Insert(tempLG.links.IndexOf(this), passLink);
                }

            }
            else // remove from 1;
                tempLG.RemoveLink(passLink, passLink.From);
        }

        // move through exclusige 0 LGs
        int ind;
        foreach (int instance in ex0) {
            tempLG = myLGs[instanceIDs.IndexOf(instance)].GetComponent<LinkGroup>();
            ind = tempLG.links.IndexOf(this);

            tempLG.RemoveLink(this, From); // Remove 0;  
            if (CompareWPtoList(From, tempLG.termWPs))
                tempLG.InsertLink(passLink, ind, true, false, From, ind + 1); // Add to 1;
            else if (CompareWPtoList(From, tempLG.startWPs))
                tempLG.InsertLink(passLink, ind, false, false, From, ind); // Add to 1;

        }

        // move through exclusive 1 LGs;
        foreach (int instance in ex1) {
            // add to 0;
            tempLG = passLink.myLGs[passLink.instanceIDs.IndexOf(instance)].GetComponent<LinkGroup>();
            ind = tempLG.links.IndexOf(passLink);
            if (CompareWPtoList(passLink.From, tempLG.startWPs))
                tempLG.InsertLink(this, ind + 1, true, false, From, ind + 1);
            else
                tempLG.InsertLink(this, ind, false, false, From, ind + 1);
        }

        // move through special;
        if (prevLink)
            foreach (int instance in prevLGs) {
                // add to 1;
                tempLG = prevLink.myLGs[prevLink.instanceIDs.IndexOf(instance)].GetComponent<LinkGroup>();
                tempLG.InsertLink(passLink, tempLG.links.IndexOf(prevLink), !CompareWPtoList(From, tempLG.startWPs), false, passLink.From, tempLG.links.IndexOf(prevLink) + 1);
            }
    }

    // Update functions;
    public void UpdateLink(bool passOvrRide) {
        // accumulater for Update Requests;
        if (passOvrRide)
            ovrRide = true;
        if (update)
            return;

        update = true;
        StartCoroutine(UpdateDelay());
    }

    protected virtual IEnumerator UpdateDelay() {
        yield return null;

        foreach (Polygon clone in Clones)
            if (ovrRide || clone.gameObject.activeInHierarchy && (lastF != transform.InverseTransformPoint(From.transform.position) || lastT != transform.InverseTransformPoint(To.transform.position))) {
                // Update Link;
                transform.position = From.transform.position;
                transform.rotation = From.transform.rotation;

                Draw(clone);

                lastF = transform.InverseTransformPoint(From.transform.position);
                lastT = transform.InverseTransformPoint(To.transform.position);
            }
        update = false;
        ovrRide = false;
    }

    // REFERENCE functions;
    protected abstract void Draw(Polygon on);

    public abstract float GetLength();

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

}
