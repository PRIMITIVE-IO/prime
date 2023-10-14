using System;
using System.Collections;
using System.Collections.Generic;
using Items;
using Object;
using UnityEngine;
using Vector;

namespace Links
{
    public abstract class Link : MonoBehaviour
    {
        public List<Polygon> Clones = new();
        public bool multi;
        public bool shown;
        public List<LinkGroup> myLGs = new();
        public bool straightLink;
        public bool detached;

        protected Vector3 lastF;
        protected Vector3 lastT;

        public Waypoint From;
        public Waypoint To;

        protected bool update;

        protected Vector3[] final;

        // state vars;
        public int state = 1; //1 - off / 2 - on;

        //  HashSet<IEnumerator> runningSS = new HashSet<IEnumerator>();

        // Calibration Vars;   
        public float LW = .5f * Settings.globalScale;
        protected float stackD = 1f * Settings.globalScale;

        public Color[] colorList = new Color[5]
            { Settings.noColor, Settings.linkOffColor, Settings.onColor, Settings.dimColor, Settings.errorColor };

        // ACTION functions;
        public IEnumerator SendAB(Polygon instance, bool forwards, int sendCD, int dataValue)
        {
            // send a var from start point to end point along waypoint path;
            DataVec SendingVar = Items.Items.NewData(new GameObject(), dataValue);
            SendingVar.transform.SetParent(transform, false);

            bool follower = false;
            if (instance.twoWayPair)
                follower = true;

            yield return StartCoroutine(Blink(instance, forwards, sendCD, follower, SendingVar));

            // on complete;
            Destroy(SendingVar.gameObject);
            SmartDestroy(instance);
        }

        public IEnumerator Blink(Polygon instance, bool forwards, int sendCD, bool follower, DataVec SendingVar)
        {
            // create path waypoints;
            Vector3[] lerpPts;
            Vector3[] followLerpPts;
            Vector3[] tempFinal = new Vector3[final.Length];
            for (int jj = 0; jj < final.Length; jj++)
                tempFinal[jj] = final[jj];

            if (!forwards)
                tempFinal = Reverse(tempFinal);
            //tempFinal = OffsetLine(tempFinal, Clones.IndexOf(instance));

            // animate;
            for (int ii = 1; ii < sendCD; ii++)
            {
                if (instance)
                {
                    // instance can get destroyed mid-anim;
                    lerpPts = LerpLine(tempFinal, ii / (float)sendCD, 0f);
                    if (!straightLink)
                    {
                        instance.DrawLine(lerpPts, LW, false, 2);
                        if (follower)
                        {
                            followLerpPts = LerpLine(tempFinal, 0f, (sendCD - ii) / (float)sendCD);
                            instance.twoWayPair.DrawLine(followLerpPts, LW, false, 2);
                        }
                    }
                    else
                    {
                        instance.transform.localPosition = Vector3.Lerp(lerpPts[0], lerpPts[1], .5f);
                        instance.transform.localScale =
                            new Vector3(LW * .5f, LW * .5f, Vector3.Distance(lerpPts[0], lerpPts[1]));
                        instance.transform.LookAt(transform.TransformPoint(lerpPts[1]));
                        if (follower)
                        {
                            instance.twoWayPair.transform.localPosition = Vector3.Lerp(tempFinal[0], lerpPts[0], .5f);
                            instance.twoWayPair.transform.localScale = new Vector3(LW * .5f, LW * .5f,
                                Vector3.Distance(tempFinal[0], lerpPts[0]));
                            instance.twoWayPair.transform.LookAt(transform.TransformPoint(lerpPts[0]));
                        }
                    }

                    if (SendingVar)
                        SendingVar.transform.localPosition = lerpPts[0];
                }

                yield return null;
            }

            if (follower)
            {
                // final position for following link;
                if (!straightLink)
                {
                    followLerpPts = LerpLine(tempFinal, 0f, 1f);
                    instance.twoWayPair.DrawLine(followLerpPts, LW, false, 2);
                }
                else
                {
                    instance.twoWayPair.transform.localPosition = Vector3.Lerp(tempFinal[0], tempFinal[1], .5f);
                    instance.twoWayPair.transform.localScale =
                        new Vector3(LW * .5f, LW * .5f, Vector3.Distance(tempFinal[0], tempFinal[1]));
                    instance.twoWayPair.transform.LookAt(transform.TransformPoint(tempFinal[1]));
                }
            }
        }

        Vector3[] OffsetLine(Vector3[] passLine, int ind)
        {
            Vector3[] retLine = new Vector3[passLine.Length];
            float intStackD = ind * stackD;
            for (int ii = 0; ii < passLine.Length; ii++)
                retLine[ii] = new Vector3(passLine[ii].x, passLine[ii].y + intStackD, passLine[ii].z);

            return retLine;
        }

        protected Vector3[] Reverse(Vector3[] pass)
        {
            Vector3[] ret = new Vector3[pass.Length];
            for (int ii = 0; ii < pass.Length; ii++)
            {
                ret[ii] = pass[pass.Length - 1 - ii];
            }

            return ret;
        }

        public IEnumerator SetState(Polygon instance, int passState, int passCD)
        {
            if (!instance.gameObject.activeInHierarchy)
                instance.gameObject.SetActive(true);
            instance.SetState(passState, passCD);

            yield return null;
        }

        public Polygon SmartClone(LinkGroup clonerLG, int stackUp)
        {
            GameObject cloneLink = Instantiate(Clones[0].gameObject);
            cloneLink.transform.SetParent(transform, false);
            cloneLink.transform.position = new Vector3(Clones[Clones.Count - 1].transform.position.x,
                Clones[Clones.Count - 1].transform.position.y + stackD * stackUp,
                Clones[Clones.Count - 1].transform.position.z);
            cloneLink.transform.rotation = Clones[Clones.Count - 1].transform.rotation;

            Polygon l = cloneLink.GetComponent<Polygon>();
            l.clonerLG = clonerLG;
            //  l.ancTrans = passAncTrans;
            Clones.Add(l);

            return l;
        }

        public Polygon FindInstance(LinkGroup clonerLG)
        {
            for (int ii = Clones.Count - 1; ii >= 1; ii--)
                if (Clones[ii].clonerLG == clonerLG)
                    return Clones[ii];

            return null;
        }

        public void SmartDestroy(Polygon instance)
        {
            if (Clones.Count > 1)
            {
                Clones.Remove(instance);
                Destroy(instance.gameObject);
            }
            else throw new Exception();
        }

        public void AutoDestroy()
        {
            StopAllCoroutines();
            From.refLinks.Remove(this);
            To.refLinks.Remove(this);

            From.myReceiveLinks.Remove(this);
            From.mySendLinks.Remove(this);
            To.myReceiveLinks.Remove(this);
            To.mySendLinks.Remove(this);

            Destroy(gameObject);
        }

        public void Show(bool passShown, bool ovrRide)
        {
            if (myLGs.Count > 0 && !ovrRide)
            {
                // if all ref LGs are hidden -> hide | else keep shown;
                bool noShow = true;
                foreach (LinkGroup lG in myLGs)
                    if (lG.built)
                    {
                        noShow = false;
                        break;
                    }

                shown = !noShow;
            }
            else
                shown = passShown; // no LGs or override -> show/hide;

            gameObject.SetActive(shown);
            if (!shown)
            {
                // cancel any update request;
                update = false;
                ovrRide = false;
            }
        }

        public void AddToLinkG(LinkGroup passLG, bool thin)
        {
            myLGs.Add(passLG);
            Show(true, false);
            if (myLGs.Count > 1 && !thin)
            {
                LW = 1.2f * Settings.globalScale;
                UpdateLink(true);
            }
        }

        public void RemoveFromLinkG(LinkGroup passLG)
        {
            myLGs.Remove(passLG);
            if (myLGs.Count == 0)
                Show(false, false);
            if (myLGs.Count == 1)
            {
                LW = .5f * Settings.globalScale;
                UpdateLink(true);
            }
        }

        public void ResetColors()
        {
            colorList = new Color[5]
                { Settings.noColor, Settings.linkOffColor, Settings.onColor, Settings.dimColor, Settings.errorColor };

            foreach (Polygon poly in Clones)
            {
                poly.colorList = colorList;
                poly.SetState(poly.state, 0);
            }
        }

        // Memsort Functions;
        bool CompareWPtoList(Waypoint passWP, Waypoint[] passList)
        {
            foreach (Waypoint wp in passList)
                if (passWP == wp)
                    return true;
            return false;
        }

        bool LGisCW(Waypoint start, Waypoint term)
        {
            if (start.parentMem.memCondWPs.IndexOf(start) > term.parentMem.memCondWPs.IndexOf(term))
                return true;

            return false;
        }

        Waypoint LGpoint(Membrane passMem, LinkGroup lG, bool start)
        {
            if (start)
            {
                foreach (Waypoint wp in lG.startWPs)
                    if (passMem.memCondWPs.Contains(wp))
                        return wp;
            }
            else
            {
                foreach (Waypoint wp in lG.termWPs)
                {
                    if (passMem.memCondWPs.Contains(wp))
                        return wp;
                }
            }

            // Debug.Log("From: " + From.name.ToString());
            // Debug.Log("lG:" + lG.name.ToString());

            return null;
        }

        public void SwapLinkGs(Link passLink, Link prevLink)
        {
            // swap all link groups asc. with myLGs;
            if (myLGs.Count == 0 && passLink.myLGs.Count == 0)
            {
                if (prevLink)
                {
                    if (prevLink.myLGs.Count == 0)
                        return;
                }
                else
                    return;
            }

            // LinkGroups that are shared by both links;
            List<LinkGroup> sharedLGs = new List<LinkGroup>();
            foreach (LinkGroup lG in myLGs)
                if (passLink.myLGs.Contains(lG))
                    sharedLGs.Add(lG);

            // LinkGroups that are exclusive to this;
            List<LinkGroup> ex0 = new List<LinkGroup>();
            foreach (LinkGroup lG in myLGs)
                if (!passLink.myLGs.Contains(lG))
                    ex0.Add(lG);

            // LinkGroups that eare exclusive to passLink;
            List<LinkGroup> ex1 = new List<LinkGroup>();
            foreach (LinkGroup lG in passLink.myLGs)
                if (!myLGs.Contains(lG))
                    ex1.Add(lG);

            // special condition where neither have the LG but passLink will need to add it;
            List<LinkGroup> prevLGs = new List<LinkGroup>();
            LinkGroup tempLG;
            if (prevLink)
            {
                foreach (LinkGroup lG in prevLink.myLGs)
                {
                    tempLG = prevLink.myLGs[prevLink.myLGs.IndexOf(lG)].GetComponent<LinkGroup>();
                    if (LGpoint(From.parentMem, tempLG, false) == From)
                        if (!LGisCW(LGpoint(From.parentMem, tempLG, true), LGpoint(From.parentMem, tempLG, false)))
                            prevLGs.Add(lG);

                    if (LGpoint(From.parentMem, tempLG, true) == From)
                        if (LGisCW(LGpoint(From.parentMem, tempLG, true), LGpoint(From.parentMem, tempLG, false)))
                            prevLGs.Add(lG);
                }
            }

            // move through shared LGs;
            foreach (LinkGroup lG in sharedLGs)
            {
                tempLG = myLGs[myLGs.IndexOf(lG)].GetComponent<LinkGroup>();
                if (!CompareWPtoList(From, tempLG.termWPs) && !CompareWPtoList(From, tempLG.startWPs))
                {
                    // Full Swap;
                    // Remove from 1;
                    //       if (From.name == "O-RBypass:exp")
                    //           Debug.Log("Instance:" + lG.ToString() + ", LG:" + tempLG.GetInstanceID().ToString());
                    tempLG.routeSeq.Remove(passLink.From);
                    tempLG.links.Remove(passLink);
                    if (LGisCW(LGpoint(From.parentMem, tempLG, true), LGpoint(From.parentMem, tempLG, false)))
                    {
                        // reinsert 1 at from + 1;
                        tempLG.routeSeq.Insert(tempLG.routeSeq.IndexOf(From) + 1, passLink.From);
                        tempLG.links.Insert(tempLG.links.IndexOf(this) + 1, passLink);
                    }
                    else
                    {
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
            foreach (LinkGroup lG in ex0)
            {
                tempLG = myLGs[myLGs.IndexOf(lG)].GetComponent<LinkGroup>();
                ind = tempLG.links.IndexOf(this);

                tempLG.RemoveLink(this, From); // Remove 0;  
                if (CompareWPtoList(From, tempLG.termWPs))
                    tempLG.InsertLink(passLink, ind, true, false, From, ind + 1); // Add to 1;
                else if (CompareWPtoList(From, tempLG.startWPs))
                    tempLG.InsertLink(passLink, ind, false, false, From, ind); // Add to 1;
            }

            // move through exclusive 1 LGs;
            foreach (LinkGroup lG in ex1)
            {
                // add to 0;
                tempLG = passLink.myLGs[passLink.myLGs.IndexOf(lG)].GetComponent<LinkGroup>();
                ind = tempLG.links.IndexOf(passLink);
                if (CompareWPtoList(passLink.From, tempLG.startWPs))
                    tempLG.InsertLink(this, ind + 1, true, false, From, ind + 1);
                else
                    tempLG.InsertLink(this, ind, false, false, From, ind + 1);
            }

            // move through special;
            if (prevLink)
                foreach (LinkGroup lG in prevLGs)
                {
                    // add to 1;
                    tempLG = prevLink.myLGs[prevLink.myLGs.IndexOf(lG)].GetComponent<LinkGroup>();
                    tempLG.InsertLink(passLink, tempLG.links.IndexOf(prevLink), !CompareWPtoList(From, tempLG.startWPs),
                        false, passLink.From, tempLG.links.IndexOf(prevLink) + 1);
                }
        }

        // Update functions;
        public void UpdateLink(bool passOvrRide)
        {
            // accumulater for Update Requests;
            if (passOvrRide)
            {
                foreach (Polygon clone in Clones)
                    PerformUpdateLink(clone);
                return;
            }

            if (update)
                return;

            update = true;
            StartCoroutine(UpdateDelay());
        }

        protected virtual IEnumerator UpdateDelay()
        {
            yield return null;

            foreach (Polygon clone in Clones)
                if (clone.gameObject.activeInHierarchy &&
                    (lastF != transform.InverseTransformPoint(From.transform.position) ||
                     lastT != transform.InverseTransformPoint(To.transform.position)))
                    PerformUpdateLink(clone);

            update = false;
        }

        public virtual void PerformUpdateLink(Polygon clone)
        {
            // Update Link;
            transform.position = From.transform.position;
            transform.rotation = From.transform.rotation;

            Draw(clone);

            lastF = transform.InverseTransformPoint(From.transform.position);
            lastT = transform.InverseTransformPoint(To.transform.position);
        }

        // REFERENCE functions;
        protected abstract void Draw(Polygon on);

        public abstract float GetLength();

        Vector3 Tangent(float R, Vector3 v1, Vector3 v2, Vector3 v3)
        {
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

            if (Rf / N != Rf / N)
            {
                // result is NaN -> return original;
                //Debug.Log("ratC:"+ratC.ToString() + ",ratA:" + ratA.ToString());
                return v1;
            }

            return Lerp15(v2, biSect, Rf / N);
        }

        Vector3 Lerp15(Vector3 A, Vector3 B, float t)
        {
            // clamp offset to a factor of 15 outside of lerp;
            if (t > 15f)
            {
                return A;
            }

            return A + (B - A) * t;
        }

        Vector3[] LerpLine(Vector3[] points, float frLerp, float bkLerp)
        {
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
            for (int ii = 1; ii < points.Length; ii++)
            {
                prevPt = points[ii - 1];
                currPt = points[ii];

                d = Vector3.Distance(prevPt, currPt);

                if (d > frFrac && frFrac > 0)
                {
                    // new front point / lerp between pts;
                    frPt = Vector3.Lerp(prevPt, currPt, frFrac / d);
                    frInd = ii - 1;
                }

                if (d > totalD - bkFrac && totalD - bkFrac > 0)
                {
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
            for (int jj = frInd + 1; jj < bkInd; jj++)
            {
                retPts[count] = points[jj];
                count++;
            }

            return retPts;
        }
    }
}