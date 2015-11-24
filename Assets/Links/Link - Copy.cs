//using UnityEngine;
//using System.Collections;
//using System.Collections.Generic;

//public class Mink : LinkContainer
//{

//    // Persistent Objects;
//    // Waypoints;
//    public List<Waypoint> waypoints = new List<Waypoint>(); // waypoints that link is anchored to;
//    List<Vector3> wayVectors = new List<Vector3>(); // trailing localPositions (normalized to Start) of waypoints;
//    List<float> offsetRs = new List<float>(); // offset radius values for each waypoint;
//    List<Vector3> offVectors = new List<Vector3>(); // actual route of link based on offsets;
//    public List<Waypoint[]> curvePairs = new List<Waypoint[]>(); // pairs of wps with curve between;
//    List<Vector3> final = new List<Vector3>(); // final list of vectors to be drawn;
//    public Waypoint startWP;
//    public Waypoint endWP;
//    int oldWPCount = 0;


//    List<LinkContainer> Clones = new List<LinkContainer>();


//    // Passenger data;
//    Vector SendingVar;

//    // Special cases;
//    public List<OBJ> objRef = new List<OBJ>(); // list of objects that are referencing this as extLink;

//    // State Vars;
//    public bool original = true;
//    public int state; // is link active or not active;
//    public bool Blocked = false; // bool to allow traffic control..;
//    public bool baseL; // flat or round link;
//    bool update = false;
//    bool shown = true;

//    // Calibration Vars;   
//    float LW = .5f;
//    float intLinkSpc = .7f; // space between links in bundle;
//    Color[] colorList = new Color[3] { Settings.noColor, Settings.linkOffColor, Settings.onColor };

//    // ACTION Functions;
//    public void LinkAB(Waypoint aWP, Waypoint bWP)
//    {
//        // make parent of this the A transform;
//        Monad passA = aWP.parent;
//        Monad passB = bWP.parent;
//        transform.parent = passB.transform;

//        // set up WP data;
//        waypoints.Clear();
//        wayVectors.Clear();
//        offsetRs.Clear();
//        offVectors.Clear();
//        curvePairs.Clear();
//        final.Clear();
//        startWP = aWP;
//        endWP = bWP;
//        AddWaypoint(endWP, 0);
//        AddWaypoint(startWP, 0);

//        // set external link references for update purposes;
//        startWP.mySendLinks.Add(this);
//        endWP.myReceiveLink = this;
//        if (passA.returnWP == aWP)
//        {
//            passA.returnLink = this;
//        }

//        // set up beginning state;
//        if (endWP.hasHandles)
//        {
//            endWP.SetToReceive(0);
//        }

//        // set external link references;
//        if (passA.GetIOFunct() && passB.GetIOFunct())
//        {
//            // link does not belong to sysIO or nucleus;
//            if (passA.GetIOFunct().parentFunctCont && passB.GetIOFunct().parentFunctCont && passA.GetIOFunct().parentFunctCont.parentObj && passB.GetIOFunct().parentFunctCont.parentObj)
//            {
//                if (passA.GetIOFunct().parentFunctCont.parentObj != passB.GetIOFunct().parentFunctCont.parentObj)
//                {
//                    // this links two object -> subject to external updates;
//                    passA.GetIOFunct().parentFunctCont.parentObj.extLinks.Add(this);
//                    objRef.Add(passA.GetIOFunct().parentFunctCont.parentObj);
//                    passB.GetIOFunct().parentFunctCont.parentObj.extLinks.Add(this);
//                    objRef.Add(passB.GetIOFunct().parentFunctCont.parentObj);

//                }
//                else if (passA.GetIOFunct().parentFunctCont.parentMem != passB.GetIOFunct().parentFunctCont.parentMem)
//                {
//                    // this links two membranes -> subject to external updates;
//                    passA.GetIOFunct().parentFunctCont.parentObj.extLinks.Add(this);
//                    objRef.Add(passA.GetIOFunct().parentFunctCont.parentObj);
//                }
//            }
//        }
//        else
//        {
//            // either send or recieve link to sysIO -> subject to external updates;
//            if (passA.name == "SYSIO")
//            {
//                passB.GetIOFunct().parentFunctCont.parentObj.extLinks.Add(this);
//                objRef.Add(passB.GetIOFunct().parentFunctCont.parentObj);
//            }
//            else if (passB.name == "SYSIO")
//            {
//                passA.GetIOFunct().parentFunctCont.parentObj.extLinks.Add(this);
//                objRef.Add(passA.GetIOFunct().parentFunctCont.parentObj);
//            }
//        }
//    }


//    public void SmartClone()
//    {
//        GameObject cloneThang = Instantiate(gameObject);
//        cloneThang.transform.parent = transform;
//        cloneThang.transform.position = transform.position;
//        cloneThang.transform.rotation = transform.rotation;

//        LinkContainer l = cloneThang.GetComponent<LinkContainer>();
//        l.original = false;

//        Clones.Add(l);
//    }

//    public void SmartDestroy()
//    {
//        if (Clones.Count > 0)
//        {
//            LinkContainer deleteMe = Clones[Clones.Count - 1];
//            Clones.Remove(deleteMe);
//            Destroy(deleteMe.gameObject);
//        }
//    }

//    public IEnumerator SmartSendAB(Vector passVar, int passCD)
//    {
//        if (original && Clones.Count > 0)
//        {
//            yield return StartCoroutine(Clones[Clones.Count - 1].SmartSendAB(passVar, passCD));
//        }
//        else
//        {
//            // send a var from start point to end point along waypoint path;
//            SendingVar = passVar;
//            SendingVar.transform.parent = transform;

//            // set up send start conditions;
//            SetTargets();
//            StartCoroutine(SetState(2, Settings.countDown));
//            SendingVar.transform.position = startWP.transform.position;
//            startWP.Release(Settings.countDown);
//            startWP.passenger = null;

//            // animate: start animation for send var and link;
//            Vector3[] lerpPts;
//            for (int ii = 1; ii < passCD; ii++)
//            {
//                final.Clear();
//                final.InsertRange(0, offVectors);
//                InsertCurves();
//                lerpPts = LerpLine(ListToArray(final), (float)ii / passCD, 0f);
//                if (baseL)
//                {
//                    DrawLine(lerpPts, LW, false);
//                }
//                else
//                {
//                    DrawLine(lerpPts, LW, false);
//                    //DrawTube(lerpPts, LW * .5f, false);
//                }

//                SendingVar.transform.localPosition = lerpPts[0];
//                yield return new WaitForFixedUpdate();
//            }

//            // on complete: var has reached end;			
//            // give var to B waypoint and add to Var List to trigger next solve;
//            endWP.Show(true, true, false);
//            endWP.ReceiveVec(SendingVar, Settings.countDown);

//            //  clean;
//            SmartDestroy();
//        }
//    }

//    //public IEnumerator SendAB(Vector passVar, int passCD)
//    //{
//    //    // send a var from start point to end point along waypoint path;
//    //    SendingVar = passVar;
//    //    SendingVar.transform.parent = transform;

//    //    // set up send start conditions;
//    //    SetTargets();
//    //    StartCoroutine(SetState(2, Settings.countDown));
//    //    SendingVar.transform.position = startWP.transform.position;
//    //    startWP.Release(Settings.countDown);
//    //    startWP.passenger = null;

//    //    // animate: start animation for send var and link;
//    //    Vector3[] lerpPts;
//    //    for (int ii = 1; ii < passCD; ii++)
//    //    {
//    //        final.Clear();
//    //        final.InsertRange(0, offVectors);
//    //        InsertCurves();
//    //        lerpPts = LerpLine(ListToArray(final), (float)ii / passCD, 0f);
//    //        if (baseL)
//    //        {
//    //            DrawLine(lerpPts, LW, false);
//    //        }
//    //        else
//    //        {
//    //            DrawLine(lerpPts, LW, false);
//    //            //DrawTube(lerpPts, LW * .5f, false);
//    //        }

//    //        SendingVar.transform.localPosition = lerpPts[0];
//    //        yield return new WaitForFixedUpdate();
//    //    }

//    //    // on complete: var has reached end;			
//    //    // give var to B waypoint and add to Var List to trigger next solve;
//    //    endWP.Show(true, true, false);
//    //    endWP.ReceiveVec(SendingVar, Settings.countDown);

//    //    //  clean;
//    //    AutoDestroy();
//    //}

//    public void AddWaypoint(Waypoint passWay, int index)
//    {
//        // insert new WP route pt in link -> create corresponding Vector data pts for route;
//        waypoints.Insert(index, passWay);
//        wayVectors.Insert(index, transform.InverseTransformPoint(passWay.transform.position));
//        float offset = 0f;
//        if (index > 0 && index < waypoints.Count - 1 && !passWay.bundleRoutes)
//        {
//            // middle WP - not bundled -> create offset multiple of index position;
//            offset = passWay.refLinks.Count * intLinkSpc + passWay.RouteIndPos(this) * intLinkSpc;
//            offVectors.Insert(index, Tangent(offsetRs[index], wayVectors[index - 1], wayVectors[index], wayVectors[index + 1]));
//        }
//        else if (passWay.parentMem)
//        {
//            // middle WP - not bundled -> create offset multiple of index position;
//            offset = passWay.RouteIndPos(this) * intLinkSpc;
//            offVectors.Insert(index, Tangent(offsetRs[index], wayVectors[index - 1], wayVectors[index], wayVectors[index + 1]));
//        }
//        else
//        {
//            // start or end WP or bundled;
//            offVectors.Insert(index, wayVectors[index]);
//        }
//        offsetRs.Insert(index, offset);

//        if (gameObject.activeInHierarchy)
//        {
//            StartCoroutine(UpdateLink());
//        }

//        passWay.refLinks.Add(this);
//    }

//    public void RemoveWaypoint(Waypoint passWay)
//    {
//        if (waypoints.Contains(passWay))
//        {
//            int ind = waypoints.IndexOf(passWay);
//            waypoints.Remove(passWay);
//            wayVectors.RemoveAt(ind);
//            offsetRs.RemoveAt(ind);
//            offVectors.RemoveAt(ind);
//            for (int ii = 0; ii < curvePairs.Count; ii++)
//            {
//                if (curvePairs[ii][0] == passWay || curvePairs[ii][1] == passWay)
//                {
//                    curvePairs.RemoveAt(ii);
//                    ii--;
//                }
//            }
//            passWay.refLinks.Remove(this);
//        }
//    }

//    public void Thread(Monad passFunct)
//    {
//        // thread link up through waypoints in each parent function until top IO reached;
//        // always add next WP to position 1 as thread is moving from end -> start;
//        switch (passFunct.name)
//        {
//            case "IO":
//                return;
//            case "COMP":
//                int wayIndx = passFunct.inputWPs.IndexOf(waypoints[1]);
//                if (wayIndx == 0 || wayIndx == 2)
//                {
//                    AddWaypoint(passFunct.GetComponent<Function>().routingWPs[0], 1); //LHS link needs to go through LHS path and then to 0;
//                }
//                else if (wayIndx == 1 || wayIndx == 3)
//                {
//                    AddWaypoint(passFunct.GetComponent<Function>().routingWPs[1], 1); //RHS link needs to go through RHS path and then to 0;
//                }
//                AddWaypoint(passFunct.returnWP, 1);
//                break;
//            case "CALL":
//                AddWaypoint(passFunct.returnWP, 1);
//                break;
//            default:
//                break;
//        }

//        // add next waypoint up that link is landing on;
//        if (passFunct.returnTo.name != "IO")
//        {
//            AddWaypoint(passFunct.returnToWP, 1);

//        }

//        StartCoroutine(UpdateLink());
//        Thread(passFunct.returnTo);
//    }

//    public void AutoDestroy()
//    {
//        StopAllCoroutines();
//        foreach (Waypoint wp in waypoints)
//        {
//            wp.refLinks.Remove(this);
//        }
//        foreach (OBJ obj in objRef)
//        {
//            obj.extLinks.Remove(this);
//        }

//        startWP.mySendLinks.Remove(this);
//        endWP.myReceiveLink = null;
//        waypoints.Clear();
//        wayVectors.Clear();
//        offsetRs.Clear();
//        offVectors.Clear();
//        curvePairs.Clear();
//        startWP = null;
//        endWP = null;
//        gameObject.SetActive(false);
//        Destroy(gameObject);
//    }

//    public void Show(bool passShow)
//    {
//        shown = passShow;
//        gameObject.SetActive(shown);
//    }

//    public IEnumerator SetState(int passState, int passCD)
//    {
//        LinkContainer operand;
//        if (original && Clones.Count > 0)
//            operand = Clones[Clones.Count - 1];
//        else
//            operand = this;
//        state = passState;
//        if (state > 0)
//        {
//            operand.gameObject.SetActive(true);
//        }

//        // animate;
//        if (isActiveAndEnabled)
//        {
//            StartCoroutine(operand.SetColor(colorList[state], passCD));
//            startWP.StartCoroutine(startWP.SetState(state, passCD));
//            if (endWP.gameObject.activeInHierarchy)
//                endWP.StartCoroutine(endWP.SetState(state, passCD));
//            for (int ii = passCD; ii >= 0; ii--)
//            {
//                yield return new WaitForFixedUpdate();
//            }
//        }
//        // on complete;
//        if (state == 0)
//        {
//            operand.gameObject.SetActive(false);
//        }
//    }

//    public IEnumerator Blink(int passCD)
//    {
//        // animate: line filling from 0 to 1;
//        Vector3[] lerpPts;
//        InsertCurves();
//        Vector3[] localPts = ListToArray(final);
//        for (int ii = passCD; ii >= 1; ii--)
//        {
//            lerpPts = LerpLine(localPts, 0f, (float)ii / passCD);
//            if (baseL)
//            {
//                DrawLine(lerpPts, LW, false);
//            }
//            else
//            {
//                DrawLine(lerpPts, LW, false);
//                //DrawTube(lerpPts, LW * .5f, false);
//            }

//            yield return new WaitForFixedUpdate();
//        }

//        // on complete;
//        if (baseL)
//        {
//            DrawLine(localPts, LW, false);
//        }
//        else
//        {
//            DrawLine(localPts, LW, false);
//            //DrawTube(localPts, LW * .5f, false);
//        }
//    }

//    // REFERENCE Functions;
//    bool SetTargets()
//    {
//        if (!original)
//            throw new System.Exception();
//        // check if WPs have moved -> update Vectors;
//        if (waypoints.Count == 0)
//        {
//            return false;
//        }

//        // check if distance has changed
//        bool upLinks = false;
//        bool[] upList = new bool[waypoints.Count];
//        Vector3 GTLpt;
//        for (int jj = 0; jj < waypoints.Count; jj++)
//        {
//            GTLpt = transform.InverseTransformPoint(waypoints[jj].transform.position);
//            if (Vector3.Distance(GTLpt, wayVectors[jj]) > .01f)
//            {
//                // mark changed WP;
//                upLinks = true;
//                wayVectors[jj] = GTLpt;
//                upList[jj] = true;
//            }
//            else
//            {
//                upList[jj] = false;
//            }
//        }

//        // check if waypoints have been added or removed;
//        if (oldWPCount != waypoints.Count)
//        {
//            upLinks = true;
//            oldWPCount = waypoints.Count;
//        }

//        if (upLinks)
//        {
//            // update offset vectors;
//            offVectors[0] = transform.InverseTransformPoint(startWP.transform.position);
//            for (int ii = 1; ii < waypoints.Count - 1; ii++)
//            {
//                if (upList[ii] && offsetRs[ii] > 0f)
//                {
//                    offVectors[ii] = Tangent(offsetRs[ii], wayVectors[ii - 1], wayVectors[ii], wayVectors[ii + 1]); // if bundled;
//                }
//                else
//                {
//                    offVectors[ii] = wayVectors[ii];
//                }
//            }
//            offVectors[offVectors.Count - 1] = transform.InverseTransformPoint(endWP.transform.position);
//        }
//        return upLinks;
//    }

//    Vector3 Tangent(float R, Vector3 v1, Vector3 v2, Vector3 v3)
//    {
//        // calculate trig position of offset point in triangular corner;
//        float d2 = Vector3.Distance(v1, v2);
//        float d1 = Vector3.Distance(v2, v3);
//        float d3 = Vector3.Distance(v1, v3);

//        float ratC = (d1 * d1 + d2 * d2 - d3 * d3) / (2f * d1 * d2);
//        float ratA = (d3 * d3 + d2 * d2 - d1 * d1) / (2f * d2 * d3);

//        float lawCosC = Mathf.Acos(ratC);
//        float lawCosA = Mathf.Acos(ratA);

//        float biSectAlpha1 = Mathf.PI - lawCosC * .5f - lawCosA;

//        float x1 = d2 * Mathf.Sin(lawCosC * .5f) / Mathf.Sin(biSectAlpha1);
//        Vector3 biSect = Vector3.Lerp(v1, v3, x1 / d3);
//        float N = d2 * Mathf.Sin(lawCosA) / Mathf.Sin(biSectAlpha1);

//        float Rf = R / Mathf.Sin(lawCosC * .5f);

//        if (Rf / N != Rf / N)
//        {
//            // result is NaN -> return original;
//            //Debug.Log("ratC:"+ratC.ToString() + ",ratA:" + ratA.ToString());
//            return v1;
//        }

//        return Lerp15(v2, biSect, Rf / N);
//    }

//    Vector3 Lerp15(Vector3 A, Vector3 B, float t)
//    {
//        // clamp offset to a factor of 15 outside of lerp;
//        if (t > 15f)
//        {
//            return A;
//        }
//        return A + (B - A) * t;
//    }

//    Vector3[] ThreePtCurve(Vector3 start, Vector3 end, Vector3 center, int numCurv)
//    {

//        Vector3[] curve = new Vector3[numCurv];
//        float d1 = Vector3.Distance(start, center);
//        float d2 = Vector3.Distance(end, center);
//        float rad = Mathf.Max(d1, d2);

//        float endAlpha = Mathf.Asin((end.x - center.x) / rad);
//        float alpha = Mathf.Asin((start.x - center.x) / rad);

//        float inc = (endAlpha - alpha) / (float)numCurv;
//        if (d1 >= d2)
//        {
//            alpha += inc;
//        }
//        Vector3 pt;
//        for (int ii = 0; ii < numCurv; ii++)
//        {
//            if (center.z > 0)
//            {
//                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z - rad * Mathf.Cos(alpha));
//            }
//            else
//            {
//                pt = new Vector3(center.x + rad * Mathf.Sin(alpha), start.y, center.z + rad * Mathf.Cos(alpha));
//            }
//            alpha += inc;
//            curve[ii] = pt;
//        }

//        return curve;
//    }

//    void InsertCurves()
//    {
//        int numCurv;
//        Vector3[] tpCurve;
//        int counter = 0;
//        Vector3 pos1;
//        Vector3 pos2;
//        int ind1;
//        foreach (Waypoint[] pair in curvePairs)
//        {
//            ind1 = waypoints.IndexOf(pair[0]);
//            pos1 = offVectors[ind1];
//            pos2 = offVectors[waypoints.IndexOf(pair[1])];
//            numCurv = System.Convert.ToInt32(Vector3.Distance(pos1, pos2) / 5f);
//            if (numCurv <= 1)
//            {
//                numCurv = 2;
//            }
//            tpCurve = ThreePtCurve(pos1, pos2, transform.InverseTransformPoint(pair[0].centObj.transform.position), numCurv);
//            final.InsertRange(ind1 + counter + 1, tpCurve);
//            counter += numCurv;
//        }

//    }

//    // UPDATE Functions;
//    public IEnumerator UpdateLink()
//    {
//        // accumulater for Update Requests;
//        if (update)
//        {
//            yield break;
//        }
//        update = true;

//        yield return new WaitForEndOfFrame();
//        PerformUpdateLink();
//        update = false;
//    }

//    void PerformUpdateLink()
//    {
//        if (gameObject.activeInHierarchy)
//        {
//            transform.position = startWP.transform.position;
//            transform.rotation = startWP.transform.rotation;
//            if (SetTargets())
//            {
//                // only move links if waypoint positions have changed;
//                final.Clear();
//                final.InsertRange(0, offVectors);
//                InsertCurves();

//                if (baseL)
//                {
//                    DrawLine(ListToArray(final), LW, false);
//                }
//                else
//                {
//                    DrawLine(ListToArray(final), LW, false);
//                    //DrawTube(GlobalToLocal(transform, ListToArray(final)), LW * .5f, false);
//                }

//                // fix - > updates WPs again after link has been initialized;
//                endWP.UpdateWPOrientation();

//                if (SendingVar)
//                {
//                    // fix for explosion;
//                    SendingVar.transform.position = startWP.transform.position;
//                }

//                foreach (LinkContainer clone in Clones)
//                {
//                    clone.transform.position = startWP.transform.position;
//                    clone.transform.rotation = startWP.transform.rotation;
//                    if (SetTargets())
//                    {
//                        // only move links if waypoint positions have changed;
//                        final.Clear();
//                        final.InsertRange(0, offVectors);
//                        InsertCurves();

//                        if (baseL)
//                        {
//                            DrawLine(ListToArray(final), LW, false);
//                        }
//                        else
//                        {
//                            DrawLine(ListToArray(final), LW, false);
//                            //DrawTube(GlobalToLocal(transform, ListToArray(final)), LW * .5f, false);
//                        }

//                        // fix - > updates WPs again after link has been initialized;
//                        endWP.UpdateWPOrientation();

//                        if (SendingVar)
//                        {
//                            // fix for explosion;
//                            SendingVar.transform.position = startWP.transform.position;
//                        }
//                    }
//                }
//            }
//        }
//    }

//}