using System.Collections.Generic;
using Function;
using Items;
using Links;
using UnityEngine;

/* MEMBRANE is a container for ExprListGC Containers;
 * Organizes fC's in patterned arrangement and allows for ObjectGC to ObjectGC or mem to mem communication;
 */

namespace Object
{
    public class Membrane : MonoBehaviour
    {
        // Persistent Objects;
        // Physical Construction;
        public List<Polygon> memRing = new();
        float ringTh = 3f * Settings.globalScale;
        public GameObject wpsAndLinks;

        // External;
        public ObjectGC parentObj;
        public List<FunctionDeclGC> fdgcList = new(); // array of function containers in membrane;
        List<LinkGroup> memLGs = new(); // link groups that pass through membrane;

        // Waypoints;
        public List<Waypoint> escWPs = new(); // list of WPs used in escape routes;
        public List<Waypoint> memCondWPs = new(); // waypoints on perimeter of mem;
        public List<Waypoint> intObWPs = new(); // list of WPs used in conduits;
        public Waypoint intMemLWP; // edge-of-membrane conduit for priv->pub escape;
        public Waypoint intMemRWP; // edge-of-membrane conduit for priv->pub escape;

        // Links;
        List<CircleLink> memCondLinks = new(); // links on perimeter of mem -> shared by all linkGroups that pass through
        public List<StraightLink> intObjLinks = new(); // list of links used in conduits;
        public List<LinkGroup> privPubLinkGs = new(); // linkGroups that pass through bypass;
        public StraightLink intMemLinkR; // priv-pub bybass;
        public StraightLink intMemLinkL; // priv-pub bybass;

        // State Vars;
        public bool pub;
        public bool exp = true;
        public bool firstExp = true;
        public bool built;

        // Animation Vars;  
        float[] expFanDeltas;
        float[] fromFanDeltas;
        float[] toFanDeltas;
        float fanSpan;

        Quaternion fromMemRot;
        Quaternion evenA;
        Quaternion directedA;

        // Mem Distance Vars; 
        public float currMemR;
        float fromMemR;
        public float toMemR = 50f * Settings.globalScale;
        public float currIoDrop;
        float fromIODrop;
        float chordA;
        float currChordA;
        float fromChordA;
        float fromPadOffset;
        float padOffset;
        float currPadOffset;

        // Calibration - Membrane Explode;
        public float ioDrop = 15f * Settings.globalScale; // distance from mem to IO;
        float minExpR = 50f * Settings.globalScale; // minimum radius from nuc center to membrane;
        float memExpPad = 45f * Settings.globalScale; // pad between priv and pub membrane;   
        float minExpSpace = 30f * Settings.globalScale; // collapsed chordal distance between functions; 

        // Calibration - Membrane Collapse;
        public float minCollapseR = 2f * Settings.globalScale;

        // INIT Functions;
        public void BuildMem()
        {
            built = true;
            wpsAndLinks = new GameObject
            {
                name = "wpsAndLinks"
            };
            wpsAndLinks.transform.SetParent(transform, false);

            // create edge rings;
            AddEdgeRing(0);
            AddEdgeRing(0);

            intMemLWP = Items.Items.NewWaypoint(false, "intMemLWP", false);
            intMemLWP.transform.SetParent(wpsAndLinks.transform, false);
            memCondWPs.Add(intMemLWP);
            intMemLWP.parentMem = this;

            intMemRWP = Items.Items.NewWaypoint(false, "intMemRWP", false);
            intMemRWP.transform.SetParent(wpsAndLinks.transform, false);
            memCondWPs.Add(intMemRWP);
            intMemRWP.parentMem = this;

            foreach (FunctionDeclGC fdgc in fdgcList)
                fdgc.BuildFunction();

            InitMemLink1();
        }

        void InitMemLink1()
        {
            // draw two cirlce links as initial membrane links;
            CircleLink newCLink = Items.Items.NewCircleLink(intMemRWP, intMemLWP, parentObj, wpsAndLinks.transform);
            newCLink.Show(false, false);
            memCondLinks.Add(newCLink);
            intMemRWP.myMemLink = newCLink;

            newCLink = Items.Items.NewCircleLink(intMemLWP, intMemRWP, parentObj, wpsAndLinks.transform);
            newCLink.Show(false, false);
            memCondLinks.Add(newCLink);
            intMemLWP.myMemLink = newCLink;
        }

        public void LinkPrivPub()
        {
            // initialize private to public conduits;
            intMemLinkR = Items.Items.NewStraightLink(intMemRWP, parentObj.pubMem.intMemRWP, wpsAndLinks.transform);
            intMemLinkL = Items.Items.NewStraightLink(intMemLWP, parentObj.pubMem.intMemLWP, wpsAndLinks.transform);

            intMemLinkR.Show(false, false);
            intMemLinkL.Show(false, false);
        }

        void AddEdgeRing(int ind)
        {
            // physical boundary piece for membrane;
            Polygon edgRing = Items.Items.NewPoly(false);
            edgRing.transform.SetParent(wpsAndLinks.transform, false);
            edgRing.transform.localPosition = Vector3.zero;
            edgRing.rend.material.color = Settings.memColor;
            memRing.Insert(ind, edgRing);
        }

        // ACTION Functions;    
        public void Explode(bool passExp, bool fanOnly, Animation anim)
        {
            // set current state vars;
            exp = passExp;
            fromMemR = toMemR;
            fromMemRot = transform.localRotation;
            fromIODrop = currIoDrop;
            fromPadOffset = currPadOffset;
            fromChordA = currChordA;
            if (fromChordA > 360f)
                fromChordA = 360f;

            if (!fanOnly)
            {
                // show mem rings / grow shrink IOs;
                if (parentObj.exp)
                    foreach (Polygon mem in memRing)
                        mem.gameObject.SetActive(true);

                foreach (FunctionDeclGC fC in fdgcList)
                    fC.ioFunct.FullSize(passExp, anim);
            }

            if (exp)
            {
                // set memR based on tallest functionC;
                toMemR = GetLFunctH();
                ioDrop = 15f * Settings.globalScale;
                padOffset = Mathf.Atan2(3f * Settings.globalScale, toMemR) * 180f / Mathf.PI;

                if (pub)
                    foreach (LinkGroup lG in parentObj.extLinkGs)
                        lG.Show(true); // show ext link groups;
            }
            else
            {
                // set memR based on collapsed size;
                toMemR = parentObj.nucleus.nucR + minCollapseR;
                ioDrop = 0f;
                padOffset = Mathf.Atan2(.1f * Settings.globalScale, toMemR) * 180f / Mathf.PI;

                foreach (FunctionDeclGC fC in fdgcList)
                    if (fC.exp)
                        fC.Explode(false, false, false, anim);

                if (!firstExp)
                {
                    foreach (FunctionDeclGC fdgc in fdgcList)
                    foreach (CallGC call in fdgc.callList)
                        call.DestroyExternal();

                    firstExp = true;
                }
            }

            if (!pub)
                parentObj.pubMem.Explode(exp, false, anim); // explode pub mem;

            if (fdgcList.Count > 0)
            {
                // Find rotation angles of functions based on final position;
                SetFromToFanDeltas();
            }
            else
            {
                fromFanDeltas[0] = 0;
                toFanDeltas[0] = 0;
            }

            // set directed / even angles;
            evenA = Quaternion.AngleAxis(-180f + 360f / Mathf.Max(fdgcList.Count, 1f) * .5f, Vector3.up);
            float biA = fanSpan * .5f;
            directedA = Quaternion.AngleAxis(biA, Vector3.down);

            // determine current minimum chordal spacing between functions based on target memR;
            if (parentObj.mode == 1)
                chordA = 360f * 5f * Settings.globalScale / ((toMemR - ioDrop) * 2f * Mathf.PI);
            else if (parentObj.mode == 0)
                chordA = 360f / Mathf.Max(fdgcList.Count, 1f);

            if (anim != null)
            {
                parentObj.EnableColliders(false);
                anim.lerperList.Add(Fanner);
                anim.onCompleteList.Add(ExplodeComplete);
            }
            else
            {
                if (!pub && exp)
                    parentObj.pubMem.toMemR = parentObj.pubMem.GetLFunctH();

                Fanner(1f);
                ExplodeComplete();
            }

            if (fdgcList.Count == 0)
            {
                // only update ring tips;
                Polygon currRing = memRing[0];
                currRing.DrawRing(currMemR + .5f * ringTh, currMemR, .1f, 0f);
                currRing.transform.localEulerAngles = new Vector3(0f, -7f, 0f);

                currRing = memRing[memRing.Count - 1];
                currRing.DrawRing(currMemR + .5f * ringTh, currMemR, .1f, 0f);
                currRing.transform.localEulerAngles = new Vector3(0f, 2f, 0f);
            }
        }

        void ExplodeComplete()
        {
            // on complete;
            if (exp && firstExp)
            {
                firstExp = false;
                foreach (FunctionDeclGC fdgc in fdgcList)
                foreach (CallGC call in fdgc.callList)
                    call.BuildExternal();
            }

            currMemR = toMemR;
            if (!pub)
            {
                SortMemCondWPs(false);
            }
            else
            {
                // Update WPs and do a full re-route on LGs;
                UpdateConduitWPs();
                SortMemCondWPs(false);
                foreach (StraightLink sL in intObjLinks)
                    sL.UpdateLink(true);

                foreach (LinkGroup lG in memLGs)
                    lG.LinkCallToIO(lG.caller, lG.receiverIO);

                if (!exp)
                    foreach (LinkGroup lG in parentObj.extLinkGs)
                        lG.Show(false); // show ext link groups;
            }

            // hide mem rings;
            if (!exp && !firstExp)
                Dstroy();
        }

        public void Dstroy()
        {
            built = false;
            foreach (Polygon mem in memRing)
                Destroy(mem.gameObject);
            memRing.Clear();

            if (!pub)
                foreach (FunctionDeclGC fdgc in fdgcList)
                    fdgc.Dstroy();
        }

        public void IntegrateFDGCtoMem(FunctionDeclGC passFC)
        {
            // add FunctionDeclGC to membrane;
            passFC.ioFunct.transform.localPosition = new Vector3(0f, 0f, toMemR);

            AddEdgeRing(memRing.Count - 1);

            // add bridge links to membrane at [0] and then allow them to be sorted to proper position;
            memCondLinks.Insert(0, passFC.bridgeLinks[1]);
            passFC.bridgeLinks[1].To = memCondWPs[0];
            memCondLinks.Insert(0, passFC.bridgeLinks[0]);

            passFC.bridgeLinks[1].center = parentObj;
            passFC.bridgeLinks[0].center = parentObj;

            // integrate external routing wps into membrane;
            memCondWPs.Insert(0, passFC.routingWPs[1]);
            memCondWPs.Insert(0, passFC.routingWPs[0]);

            passFC.routingWPs[1].parentMem = this;
            passFC.routingWPs[0].parentMem = this;

            escWPs.Add(passFC.routingWPs[1]);
            escWPs.Add(passFC.routingWPs[0]);

            passFC.routingWPs[1].transform.SetParent(wpsAndLinks.transform, true);
            passFC.routingWPs[0].transform.SetParent(wpsAndLinks.transform, true);

            AlignEscWPs();
            SortMemCondWPs(false);
        }

        void IntegratePubAndPrivMems(FunctionDeclGC passFC)
        {
            if (pub && parentObj.exp)
            {
                // attach bottom routing wps to other priv membrane;
                parentObj.privMem.AddEscWP(passFC.routingWPs[3]);
                parentObj.privMem.AddEscWP(passFC.routingWPs[2]);

                parentObj.privMem.escWPs.Add(passFC.routingWPs[3]);
                parentObj.privMem.escWPs.Add(passFC.routingWPs[2]);
            }
        }

        public void SetState(int passState, int passCD)
        {
            foreach (FunctionDeclGC functC in fdgcList)
                functC.SetState(passState, passCD);
        }

        /*
    public void AddCenterWP() {
        Waypoint newWP = AddIntObjWP("Conduit:" + parentObj.name.ToString() + "->" + "CenterPt");
        newWP.pairCond = parentObj.parentObjGroup.centerWP;
        AddIntObjLink(newWP);
    }
    */

        Waypoint AddIntObjWP(string labelN)
        {
            Waypoint newWP = Items.Items.NewWaypoint(false, labelN, false);
            newWP.transform.SetParent(wpsAndLinks.transform, false);
            newWP.parentMem = this;
            intObWPs.Add(newWP);
            newWP.centObj = parentObj;
            return newWP;
        }

        StraightLink AddIntObjLink(Waypoint newWP)
        {
            StraightLink newLink = Items.Items.NewStraightLink(newWP, newWP.pairCond, parentObj.osc.psc.transform);
            intObjLinks.Add(newLink);
            newLink.Show(false, false);
            newWP.myIntObjLink = newLink;

            return newLink;
        }

        public Waypoint AddIntObjWPLink(ObjectGC refObjectGC, bool first)
        {
            // create a WP as a conduit from this ObjectGC to another ObjectGC;
            Waypoint newWP = AddIntObjWP("Conduit:" + parentObj.name + "->" + refObjectGC.name);

            newWP.myObj = refObjectGC;

            if (first)
            {
                // create echo WP on other ObjectGC (only once);
                newWP.pairCond = refObjectGC.pubMem.AddIntObjWPLink(parentObj, false);
                newWP.pairCond.pairCond = newWP;

                StraightLink newLink = AddIntObjLink(newWP);
                newWP.pairCond.myIntObjLink = newLink;
            }

            return newWP;
        }

        public void AddEscWP(Waypoint passWP)
        {
            memCondWPs.Insert(0, passWP);
            passWP.transform.SetParent(wpsAndLinks.transform, true);
            passWP.parentMem = this;

            CircleLink newCLink = Items.Items.NewCircleLink(passWP, memCondWPs[1], parentObj, wpsAndLinks.transform);
            newCLink.Show(false, false);
            memCondLinks.Insert(0, newCLink);
            passWP.myMemLink = newCLink;

            //  StartCoroutine(Fan(0));
        }

        public void AddCircLinks(Waypoint wp1, Waypoint wp2, LinkGroup passLG)
        {
            if (!memLGs.Contains(passLG))
                memLGs.Add(passLG);

            int ind1 = memCondWPs.IndexOf(wp1);
            int ind2 = memCondWPs.IndexOf(wp2);

            int inc = 1;
            int mod = 0;
            bool forward = true;
            if (ind1 > ind2)
            {
                inc = -1;
                mod = 1;
                forward = false;
            }

            int currInd = ind1 - mod;
            int destInd = passLG.routeSeq.IndexOf(wp1);
            if (destInd < 0 || destInd > passLG.links.Count)
                destInd = passLG.links.Count;

            if (currInd < 0)
                return;
            while (currInd != ind2 - mod)
            {
                passLG.InsertLink(memCondWPs[currInd].myMemLink, destInd, forward, false);
                //passLG.AddLink(memCondWPs[currInd].myMemLink, forward, false);
                currInd += inc;
                destInd++;
                if (currInd < 0)
                    break;
            }
        }

        public void Sort(ProgramSC psc)
        {
            foreach (FunctionDeclGC fC2 in fdgcList)
                fC2.conScore += fC2.fdsc.Score(psc, false);
        }

        // ANIMATION Functions;
        void Fanner(float lerp)
        {
            currMemR = Mathf.Lerp(fromMemR, toMemR, lerp);
            currIoDrop = Mathf.Lerp(fromIODrop, ioDrop, lerp);
            currChordA = Mathf.Lerp(fromChordA, chordA, lerp);
            currPadOffset = Mathf.Lerp(fromPadOffset, padOffset, lerp);

            // set far left ring;
            Polygon currRing = memRing[0];
            currRing.DrawRing(currMemR - currIoDrop + .5f * ringTh, currMemR - currIoDrop - 0f * ringTh,
                currPadOffset * 6f / 360f, 0f);
            currRing.transform.localRotation = Quaternion.AngleAxis(-currPadOffset * 7f, transform.up);

            // set all functCs and stack functCs to memR and fan angle;
            FunctionDeclGC functC;
            for (int ii = 0; ii < fdgcList.Count; ii++)
            {
                functC = fdgcList[ii];
                functC.ioFunct.transform.localPosition = new Vector3(0f, 0f, currMemR - currIoDrop);
                functC.monadList[0].transform.localPosition = functC.monadList[0].transform.parent
                    .InverseTransformPoint(functC.ioFunct.inputWPs[0].transform.position);

                if (ii > 0)
                {
                    // set fC's rotation based on previous fC's rotation + delta between the two;
                    functC.transform.localRotation = fdgcList[ii - 1].transform.localRotation *
                                                     Quaternion.AngleAxis(
                                                         Mathf.Lerp(fromFanDeltas[ii - 1], toFanDeltas[ii - 1], lerp),
                                                         transform.up);

                    // update ring in between;
                    currRing = memRing[ii];
                    currRing.DrawRing(currMemR - currIoDrop + .5f * ringTh, currMemR - currIoDrop - .5f * ringTh,
                        (Mathf.Lerp(fromFanDeltas[ii - 1], toFanDeltas[ii - 1], lerp) - currPadOffset * 2f) / 360f, 0f);
                    currRing.transform.localRotation = fdgcList[ii - 1].transform.localRotation *
                                                       Quaternion.AngleAxis(currPadOffset, transform.up);
                }
            }

            // center membrane;
            if (parentObj.mode == 1)
                transform.localRotation = Quaternion.Lerp(fromMemRot, directedA, lerp);
            else
                transform.localRotation = Quaternion.Lerp(fromMemRot, evenA, lerp);

            // set far right ring;
            currRing = memRing[memRing.Count - 1];
            currRing.DrawRing(currMemR - currIoDrop + .5f * ringTh, currMemR - currIoDrop - 0f * ringTh,
                currPadOffset * 6f / 360f, 0f);
            if (fdgcList.Count > 0)
                currRing.transform.localRotation = fdgcList[fdgcList.Count - 1].transform.localRotation *
                                                   Quaternion.AngleAxis(currPadOffset, transform.up);

            // Update links and WPs;
            if (pub)
                UpdateConduitWPs(); // update conduit to conduit connections as ObjectGC position is changing;
            UpdateIntMemWPs();
            UpdateExtWPsAndLGs();
        }

        void UpdateExtWPsAndLGs()
        {
            // Determine if private mem lGs have changed privPub route from L <-> R;
            if (!pub)
                foreach (LinkGroup lG in privPubLinkGs)
                    if (lG.gameObject.activeInHierarchy)
                        lG.UpdatePrivPubCond();

            if (exp) // Determine if lGs have changed entry to IOs from L <-> R;
                foreach (LinkGroup lG in memLGs)
                    if (lG.gameObject.activeInHierarchy && lG.links.Count > 0)
                        lG.UpdateRouteEnd();

            // Align all WPs for escape and in membrane;         
            AlignEscWPs();
            SortMemCondWPs(false);
        }

        void AlignEscWPs()
        {
            // realign escape WPs to be parallel with their respective functions;
            float alpha;
            float parAng;
            foreach (Waypoint escWP in escWPs)
            {
                if (escWP.escUp)
                {
                    // find the parallel angle of the parent callF's side routingWP -> place WP directly above side routingWP;
                    if (exp)
                    {
                        if (escWP.rhs)
                            parAng = Mathf.Atan2(escWP.myEscFC.currRW, currMemR) * 180f / Mathf.PI;
                        else
                            parAng = Mathf.Atan2(escWP.myEscFC.currLW, currMemR) * 180f / Mathf.PI;
                    }
                    else
                        parAng = 0f;

                    if (this == escWP.myParentIO.parentFDGC.parentMem)
                        // esc and parent are on same mem -> adjust to current angle of parentFC ->;
                        alpha = (escWP.myParentIO.parentFDGC.transform.localEulerAngles.y + parAng) * Mathf.PI / 180f;
                    else
                    {
                        // esc is on pub and parent is on priv -> factor in angle diff between membranes;
                        float memDiff = transform.eulerAngles.y -
                                        escWP.myParentIO.parentFDGC.parentMem.transform.eulerAngles.y;
                        alpha = (escWP.myParentIO.parentFDGC.transform.localEulerAngles.y + parAng - memDiff) * Mathf.PI /
                                180f;
                    }

                    escWP.MoveTo(new Vector3(currMemR * Mathf.Sin(alpha), 0f, currMemR * Mathf.Cos(alpha)));
                }
                else
                {
                    // drop wp straight down to lower mem/nuc;
                    float lerpRat;
                    if (!escWP.toNuc) // mem to mem;
                        lerpRat = parentObj.privMem.currMemR / Vector3.Distance(parentObj.transform.position,
                            escWP.myParentIO.transform.position);
                    else // mem to nuc;
                        lerpRat = (parentObj.nucleus.nucR + 9f * Settings.globalScale) /
                                  Vector3.Distance(parentObj.transform.position, escWP.myParentIO.transform.position);

                    escWP.MoveToPos(
                        Vector3.Lerp(parentObj.transform.position, escWP.myParentIO.transform.position, lerpRat));
                }

                // update links (WPs aren't necessarily moving so they won't automatically update refLinks);
                if (escWP.myTipGroup)
                    escWP.myEscFC.UpdateTipGroup(escWP);
            }
        }

        // REFERENCE Functions;
        public void InitDeltaArrays()
        {
            int length = fdgcList.Count - 1;
            if (length <= 0)
                length = 1;

            expFanDeltas = new float[length];
            fromFanDeltas = new float[length];
            toFanDeltas = new float[length];
        }

        void SetExpFanDeltas(FunctionDeclGC fdgc1, FunctionDeclGC fdgc2)
        {
            // not optimized yet - need to determine optimal spacing based on memR;
            // Set expanded fan angles for animation reference;        
            fdgc1.ShowAllBounds(true);
            fdgc2.ShowAllBounds(true);

            Quaternion loc1 = fdgc1.transform.localRotation;
            Quaternion loc2 = fdgc2.transform.localRotation;

            fdgc1.transform.localRotation = Quaternion.identity;
            fdgc1.ioFunct.transform.localPosition = new Vector3(0f, 0f, toMemR - ioDrop);
            fdgc1.monadList[0].transform.localPosition = fdgc1.monadList[0].transform.parent
                .InverseTransformPoint(fdgc1.ioFunct.inputWPs[0].transform.position);


            fdgc2.transform.localRotation = Quaternion.identity;
            fdgc2.ioFunct.transform.localPosition = new Vector3(0f, 0f, toMemR - ioDrop);
            fdgc2.monadList[0].transform.localPosition = fdgc2.monadList[0].transform.parent
                .InverseTransformPoint(fdgc2.ioFunct.inputWPs[0].transform.position);


            // space fC's at final position and determine if they are colliding with neighbors -> space incrementally;
            float minAlpha = Mathf.Atan(minExpSpace / toMemR) * 180f / Mathf.PI;
            fdgc2.transform.Rotate(Vector3.up * minAlpha);

            // space incrementally;
            int subCount = 0;
            while (Collision(fdgc1, fdgc2))
            {
                fdgc2.transform.Rotate(Vector3.up * 5f);
                subCount++;
                if (subCount > 20)
                    break; // infinite loop protection;
            }

            fdgc2.transform.Rotate(Vector3.up * 5f);

            expFanDeltas[fdgcList.IndexOf(fdgc1)] =
                Quaternion.Angle(fdgc1.transform.localRotation, fdgc2.transform.localRotation);

            // reset all rotational positions;
            fdgc1.transform.localRotation = loc1;
            fdgc2.transform.localRotation = loc2;

            fdgc1.ShowAllBounds(false);
            fdgc2.ShowAllBounds(false);
        }

        void SetFromToFanDeltas()
        {
            // set current rotation values;
            for (int ii = 0; ii < fdgcList.Count - 1; ii++)
                fromFanDeltas[ii] = Quaternion.Angle(fdgcList[ii + 1].transform.localRotation,
                    fdgcList[ii].transform.localRotation);

            // check parent obj mode -> set minimum angular distance between functions;
            float minAlpha = 0f;
            if (parentObj.mode == 1)
                minAlpha = Mathf.Atan2(minExpSpace, toMemR) * 180f / Mathf.PI; // directed;
            else if (parentObj.mode == 0)
                minAlpha = 360f / (expFanDeltas.Length + 1); // fan;

            // set final fan angles for animation reference;
            for (int ii = 0; ii < fdgcList.Count - 1; ii++)
            {
                if (!fdgcList[ii].exp && !fdgcList[ii + 1].exp)
                    toFanDeltas[ii] = minAlpha; // fully collapsed neighbor functions;               
                else if (fdgcList[ii].exp && fdgcList[ii + 1].exp)
                {
                    SetExpFanDeltas(fdgcList[ii], fdgcList[ii + 1]);
                    toFanDeltas[ii] = expFanDeltas[ii]; // fully exploded neighbor functions;
                }
                else
                {
                    // set to max of minAlpha and left/right side of neighbor function;
                    if (fdgcList[ii].exp && !fdgcList[ii + 1].exp)
                        toFanDeltas[ii] = Mathf.Max(minAlpha,
                            Mathf.Atan2(Mathf.Abs(fdgcList[ii + 1].negW) + 10f * Settings.globalScale, toMemR) * 180f /
                            Mathf.PI);
                    else if (!fdgcList[ii].exp && fdgcList[ii + 1].exp)
                        toFanDeltas[ii] = Mathf.Max(minAlpha,
                            Mathf.Atan2(Mathf.Abs(fdgcList[ii].posW) + 10f * Settings.globalScale, toMemR) * 180f /
                            Mathf.PI);
                }
            }

            // calculate total span of fan;
            fanSpan = 0f;
            foreach (float f in toFanDeltas)
                fanSpan += f;
        }

        float CenterAng()
        {
            if (parentObj.mode == 1)
            {
                float testAng = 0f;
                foreach (FunctionDeclGC fC in fdgcList)
                    if (fC.transform.localEulerAngles.y > testAng)
                        testAng = fC.transform.localEulerAngles.y;

                return testAng * .5f;
            }

            return 0;
        }

        public bool AllCollapsed()
        {
            // determine if all fC's in membrane are currently collapsed;
            foreach (FunctionDeclGC fC in fdgcList)
                if (fC.exp)
                    return false;
            return true;
        }

        bool Collision(FunctionDeclGC fdgc1, FunctionDeclGC fdgc2)
        {
            // checks custom collision;
            if (!fdgc1.exp && !fdgc2.exp)
                return fdgc1.ioFunct.boundingBox.Collides(fdgc2.ioFunct.boundingBox);

            foreach (Monad mon1 in fdgc1.monadList)
                if (mon1.boundingBox)
                    if (mon1.boundingBox.gameObject.activeInHierarchy)
                        foreach (Monad mon2 in fdgc2.monadList)
                            if (mon2.boundingBox)
                                if (mon2.boundingBox.gameObject.activeInHierarchy)
                                    if (mon1.boundingBox.Collides(mon2.boundingBox))
                                        return true;

            return false;
        }

        public float GetLFunctH()
        {
            // find tallest functionC;
            if (!pub && fdgcList.Count == 0)
                return
                    minExpR - memExpPad *
                    .5f; // return minR with memPad cancelled out as result of pubMem inquiry about empty privMem;

            if (pub)
                minExpR = parentObj.privMem.GetLFunctH() +
                          memExpPad; // default pubMin starts at priv mem radius;            

            float largest = minExpR + parentObj.nucleus.nucR;

            float test;
            foreach (FunctionDeclGC functC in fdgcList)
                if (functC.exp)
                {
                    test = functC.GetFCH() + minExpR;
                    if (test > largest)
                        largest = test;
                }

            return largest;
        }

        void SortMemCondWPs(bool doLGSwaps)
        {
            Waypoint wp1;
            Waypoint wp2;
            float a1;
            float a2;

            for (int ii = 0; ii < memCondWPs.Count - 1; ii++)
            {
                wp1 = memCondWPs[ii];
                wp2 = memCondWPs[ii + 1];

                a1 = Mathf.Atan2(wp1.transform.localPosition.z, wp1.transform.localPosition.x);
                a2 = Mathf.Atan2(wp2.transform.localPosition.z, wp2.transform.localPosition.x);

                if (a1 > a2)
                {
                    if (doLGSwaps)
                    {
                        // swap linkGroups asc. with wps;
                        if (ii > 0)
                            wp1.myMemLink.SwapLinkGs(wp2.myMemLink, memCondWPs[ii - 1].myMemLink);
                        else
                            wp1.myMemLink.SwapLinkGs(wp2.myMemLink, null);
                    }

                    // swap positions of WPs;
                    memCondWPs[ii] = wp2;
                    memCondWPs[ii + 1] = wp1;

                    if (ii < memCondWPs.Count - 2)
                    {
                        wp1.myMemLink.To = memCondWPs[ii + 2];
                        if (wp1.myMemLink.gameObject.activeInHierarchy)
                            wp1.myMemLink.UpdateLink(false);
                    }
                    else
                    {
                        // extreme end is hidden;
                        wp1.myMemLink.To = wp2;
                        wp1.myMemLink.Show(false, false);
                    }

                    wp2.myMemLink.To = wp1;
                    if (wp2.myMemLink.gameObject.activeInHierarchy)
                        wp2.myMemLink.UpdateLink(false);

                    if (ii > 0)
                    {
                        memCondWPs[ii - 1].myMemLink.To = wp2;
                        ii -= 2;
                    }
                }
                else if (wp1.myMemLink)
                {
                    wp1.myMemLink.To = wp2;
                    if (wp1.myMemLink.gameObject.activeInHierarchy)
                        wp1.myMemLink.UpdateLink(false);
                    if (ii == memCondWPs.Count - 2)
                    {
                        // extreme end is hidden;
                        wp2.myMemLink.To = wp1;
                        wp2.myMemLink.Show(false, false);
                    }
                }
            }
        }

        public bool ForRev(Waypoint wp1, Waypoint wp2)
        {
            // determine if path from wp1 to wp2 goes "forward" through circleLinks or "reverse";
            if (memCondWPs.IndexOf(wp1) > memCondWPs.IndexOf(wp2))
                return true;
            return false;
        }

        // UPDATE Functions;
        public void UpdateIntMemWPs()
        {
            float pad = currChordA * 3f * Mathf.PI / 180f;
            if (pub)
            {
                // place intObWPs at edges of pub membrane;
                intMemLWP.MoveTo(new Vector3(currMemR * Mathf.Sin(-pad), 0f, currMemR * Mathf.Cos(-pad)));
                intMemRWP.MoveTo(new Vector3(currMemR * Mathf.Sin(fanSpan * Mathf.PI / 180f + pad), 0f,
                    currMemR * Mathf.Cos(fanSpan * Mathf.PI / 180f + pad)));
            }
            else
            {
                intMemLWP.MoveToPos(Vector3.Lerp(parentObj.transform.position,
                    parentObj.pubMem.intMemLWP.transform.position, currMemR / parentObj.pubMem.currMemR));
                intMemRWP.MoveToPos(Vector3.Lerp(parentObj.transform.position,
                    parentObj.pubMem.intMemRWP.transform.position, currMemR / parentObj.pubMem.currMemR));
            }
        }

        public void UpdateConduitWPs()
        {
            // center all conduit WPs between two ObjectGCs and space at memR;
            //  float d;
            foreach (Waypoint intObWP in intObWPs)
            {
                if (intObWP.myObj)
                {
                    // ObjectGC to ObjectGC link;
                    UpdateConduitWP(intObWP);
                    intObWP.pairCond.parentMem.UpdateConduitWP(intObWP.pairCond);
                }
                // ObjGroup central point;
                //          d = currMemR / Vector3.Distance(transform.position, parentObj.parentObjGroup.centerWP.transform.position);
                //           intObWP.MoveToPos(Vector3.Lerp(transform.position, parentObj.parentObjGroup.centerWP.transform.position, d));
            }
        }

        void UpdateConduitWP(Waypoint intObWP)
        {
            // center pass intObWP on line between centers of two ObjectGCs and lerp to parent ObjectGC public mem radius;
            float d = currMemR / Vector3.Distance(parentObj.transform.position, intObWP.myObj.transform.position);
            intObWP.MoveToPos(Vector3.Lerp(parentObj.transform.position, intObWP.myObj.transform.position, d));
            SortMemCondWPs(false);
        }
    }
}