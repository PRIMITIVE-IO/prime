using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/* MEMBRANE is a container for Function Containers; 
 * Organizes fC's in patterned arrangement and allows for OBJ to OBJ or mem to mem communication;
 */

public class Membrane : MonoBehaviour {

    // Persistent Objects;
    // Physical Construction;
    public List<Polygon> memRing = new List<Polygon>();
    float ringTh = 3f * Settings.globalScale;
    float smallTh = 1f * Settings.globalScale;
    float edgeLength = 3f;

    // External;
    public OBJ parentObj;
    public List<FunctCont> functCList = new List<FunctCont>(); // array of function containers in membrane;
    public List<CallFunct> callFuncts = new List<CallFunct>(); // list of call functions that escape to membrane;
    List<LinkGroup> memLGs = new List<LinkGroup>(); // link groups that pass through membrane;

    // Waypoints;
    public List<Waypoint> escWPs = new List<Waypoint>(); // list of WPs used in escape routes;
    public List<Waypoint> memCondWPs = new List<Waypoint>(); // waypoints on perimeter of mem;
    public List<Waypoint> intObWPs = new List<Waypoint>(); // list of WPs used in conduits;
    public Waypoint intMemLWP; // edge-of-membrane conduit for priv->pub escape;
    public Waypoint intMemRWP; // edge-of-membrane conduit for priv->pub escape;

    // Links;
    List<CircleLink> memCondLinks = new List<CircleLink>(); // links on perimeter of mem -> shared by all linkGroups that pass through
    public List<StraightLink> intObjLinks = new List<StraightLink>(); // list of links used in conduits;
    public List<LinkGroup> privPubLinkGs = new List<LinkGroup>(); // linkGroups that pass through bypass;
    public StraightLink intMemLinkR; // priv-pub bybass;
    public StraightLink intMemLinkL; // priv-pub bybass;

    // State Vars;
    public bool pub = false;
    public bool exp = true;

    // Animation Vars;    
    Quaternion[] fromFanAngles;
    Quaternion[] toFanAngles;
    float[] expFanDeltas;
    Quaternion fromMemRot;
    Quaternion evenA;
    Quaternion directedA;
    bool changed = true;
    public float currMemR;
    float fromMemR;

    // Mem Distance Vars;
    public float ioDrop = 15f * Settings.globalScale; // distance from mem to IO;
    public float memR = 50f * Settings.globalScale; // current absolute radius of membrane;

    // Calibration - Membrane Explode;
    float minExpR = 50f * Settings.globalScale; // minimum radius from nuc center to membrane;
    float memExpPad = 45f * Settings.globalScale; // pad between priv and pub membrane;   
    float minExpSpace = 30f * Settings.globalScale; // collapsed chordal distance between functions; 

    // Calibration - Membrane Collapse;
    public float minCollapseR = 2f * Settings.globalScale;

    // INIT Functions;
    void Awake() {
        // create edge rings;
        AddEdgeRing(0);
        AddEdgeRing(0);

        intMemLWP = Items.NewWaypoint(false, "intMemLWP", false);
        intMemLWP.transform.parent = transform;
        memCondWPs.Add(intMemLWP);
        intMemLWP.parentMem = this;

        intMemRWP = Items.NewWaypoint(false, "intMemRWP", false);
        intMemRWP.transform.parent = transform;
        memCondWPs.Add(intMemRWP);
        intMemRWP.parentMem = this;

    }

    public void InitMemLink1() {
        // draw two cirlce links as initial membrane links;
        CircleLink newCLink = Items.NewCircleLink(intMemRWP, intMemLWP, parentObj, transform);
        newCLink.Show(false, false);
        memCondLinks.Add(newCLink);
        intMemRWP.myMemLink = newCLink;

        newCLink = Items.NewCircleLink(intMemLWP, intMemRWP, parentObj, transform);
        newCLink.Show(false, false);
        memCondLinks.Add(newCLink);
        intMemLWP.myMemLink = newCLink;
    }

    public void LinkPrivPub() {
        // initialize private to public conduits;
        intMemLinkR = Items.NewStraightLink(intMemRWP, parentObj.pubMem.intMemRWP, transform);
        intMemLinkL = Items.NewStraightLink(intMemLWP, parentObj.pubMem.intMemLWP, transform);

        intMemLinkR.Show(false, false);
        intMemLinkL.Show(false, false);

    }

    void AddEdgeRing(int ind) {
        // physical boundary piece for membrane;
        Polygon edgRing = Items.NewPoly(false);
        edgRing.curPrct = 0f;
        edgRing.transform.parent = transform;
        edgRing.transform.localPosition = Vector3.zero;
        edgRing.rend.material.color = Settings.memColor;
        memRing.Insert(ind, edgRing);
    }

    // ACTION Functions;    
    public void Explode(bool passExp, Animation anim) {
        // set current state vars;
        exp = passExp;
        fromMemR = memR;
        fromMemRot = transform.localRotation;

        // show mem rings / grow shrink IOs;
        if (parentObj.exp)
            foreach (Polygon mem in memRing)
                mem.gameObject.SetActive(true);
        foreach (FunctCont fC in functCList)
            fC.ioFunct.FullSize(passExp, anim);

        if (exp) {
            // set memR based on tallest functionC;
            memR = GetLFunctH();
            ioDrop = 15f * Settings.globalScale;
        }
        else {
            // set memR based on collapsed size;
            memR = parentObj.nucleus.nucR + minCollapseR;
            ioDrop = 0f;

            // hide ext link groups;
            if (pub)
                foreach (LinkGroup lG in parentObj.extLinkGs)
                    lG.Show(false);
        }

        if (functCList.Count > 0) {
            // Find rotation angles of functions based on final position;
            if (changed)
                SetFanDeltas();
            SetFromToFanAngles();
        }
        else {
            fromFanAngles = new Quaternion[1] { Quaternion.identity };
            toFanAngles = new Quaternion[1] { Quaternion.identity };
        }

        // set directed / even angles;
        evenA = Quaternion.AngleAxis(-180f + 360f / Mathf.Max((float)functCList.Count, 1f) * .5f, Vector3.up);
        float biA = Quaternion.Angle(toFanAngles[0], toFanAngles[toFanAngles.Length - 1]) * .5f;
        if (toFanAngles.Length > 2)
            if (Quaternion.Angle(toFanAngles[0], toFanAngles[toFanAngles.Length - 1]) <= Quaternion.Angle(toFanAngles[0], toFanAngles[toFanAngles.Length - 2]))
                biA = Quaternion.Angle(toFanAngles[0], Quaternion.Inverse(toFanAngles[toFanAngles.Length - 1])) * .5f;

        directedA = Quaternion.AngleAxis(biA, Vector3.down);

        // ensure that functCs are all collapsed;
        foreach (FunctCont fC in functCList)
            fC.Explode(false, false, false, anim);

        if (anim != null) {
            anim.lerperList.Add(Fanner);
            anim.onCompleteList.Add(ExplodeComplete);
        }
        else {
            if (!pub && exp) {
                parentObj.pubMem.memR = parentObj.pubMem.GetLFunctH();
                //            parentObj.pubMem.UpdateIntMemWPs(360f * 5f * Settings.globalScale / ((parentObj.pubMem.memR - ioDrop) * 2f * Mathf.PI), 1f);
            }

            Fanner(1f);
            ExplodeComplete();
        }

        if (functCList.Count == 0) {
            // only update ring tips;
            Polygon currRing = memRing[0];
            UpdateEdgeRing(currRing, .1f, 1f, false);
            currRing.transform.localEulerAngles = new Vector3(0f, -7f, 0f);

            currRing = memRing[memRing.Count - 1];
            UpdateEdgeRing(currRing, .1f, 1f, false);
            currRing.transform.localEulerAngles = new Vector3(0f, 2f, 0f);
        }
    }

    void ExplodeComplete() {
        // on complete;
        currMemR = memR;
        if (!pub) {
            if (!exp)
                gameObject.SetActive(false);
        }
        else {
            if (exp) // show ext link groups;
                foreach (LinkGroup lG in parentObj.extLinkGs)
                    lG.Show(true);

            // ensure that intObLinks remain active;            
            foreach (StraightLink sL in intObjLinks)
                if (sL.myLGs.Count > 0) {
                    sL.Show(true, true);
                    sL.UpdateLink(true);
                }

            // wait for parent object thread to finish retraction;
            UpdateConduitWPs();
            SortMemCondWPs(false, true);
            foreach (StraightLink sL in intObjLinks)
                sL.UpdateLink(true);
        }

        if (!exp)
            foreach (Polygon mem in memRing)
                mem.gameObject.SetActive(false);


    }

    public void AddFunctCont(FunctCont passFC) {
        // physically add FunctCont to membrane;
        // functCList.Add(passFC); ..... already added by MasterSort()
        passFC.transform.SetParent(transform, false);
        passFC.parentMem = this;
        passFC.ioFunct.transform.localPosition = new Vector3(0f, 0f, memR);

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

        passFC.routingWPs[1].transform.SetParent(transform, true);
        passFC.routingWPs[0].transform.SetParent(transform, true);

        if (pub) {
            // attach bottom routing wps to other priv membrane;
            parentObj.privMem.AddEscWP(passFC.routingWPs[3]);
            parentObj.privMem.AddEscWP(passFC.routingWPs[2]);

            parentObj.privMem.escWPs.Add(passFC.routingWPs[3]);
            parentObj.privMem.escWPs.Add(passFC.routingWPs[2]);
        }
        else {
            passFC.routingWPs[3].transform.SetParent(passFC.transform, false);
            passFC.routingWPs[2].transform.SetParent(passFC.transform, false);
        }

        AlignEscWPs(1f);
        SortMemCondWPs(false, true);
    }

    public void SetState(int passState, int passCD) {
        foreach (FunctCont functC in functCList)
            functC.SetState(passState, passCD);
    }

    public void AddCenterWP() {
        Waypoint newWP = AddIntObjWP("Conduit:" + parentObj.name.ToString() + "->" + "CenterPt");
        newWP.pairCond = parentObj.parentObjGroup.centerWP;
        AddIntObjLink(newWP);
    }

    Waypoint AddIntObjWP(string labelN) {
        Waypoint newWP = Items.NewWaypoint(false, labelN, false);
        newWP.transform.SetParent(transform, false);
        newWP.parentMem = this;
        intObWPs.Add(newWP);
        newWP.centObj = parentObj;
        return newWP;
    }

    StraightLink AddIntObjLink(Waypoint newWP) {
        StraightLink newLink = Items.NewStraightLink(newWP, newWP.pairCond, parentObj.parentObjGroup.transform);
        intObjLinks.Add(newLink);
        newLink.Show(false, false);
        newWP.myIntObjLink = newLink;

        return newLink;
    }

    public Waypoint AddIntObjWPLink(OBJ refOBJ, bool first) {
        // create a WP as a conduit from this OBJ to another OBJ;
        Waypoint newWP = AddIntObjWP("Conduit:" + parentObj.name.ToString() + "->" + refOBJ.name.ToString());

        newWP.myObj = refOBJ;

        if (first) {
            // create echo WP on other OBJ (only once);
            newWP.pairCond = refOBJ.pubMem.AddIntObjWPLink(parentObj, false);
            newWP.pairCond.pairCond = newWP;

            StraightLink newLink = AddIntObjLink(newWP);
            newWP.pairCond.myIntObjLink = newLink;
        }

        return newWP;
    }

    public void AddEscWP(Waypoint passWP) {
        memCondWPs.Insert(0, passWP);
        passWP.transform.SetParent(transform);
        passWP.parentMem = this;

        CircleLink newCLink = Items.NewCircleLink(passWP, memCondWPs[1], parentObj, transform);
        newCLink.Show(false, false);
        memCondLinks.Insert(0, newCLink);
        passWP.myMemLink = newCLink;

        //  StartCoroutine(Fan(0));
    }

    public void AddCircLinks(Waypoint wp1, Waypoint wp2, LinkGroup passLG) {
        if (!memLGs.Contains(passLG))
            memLGs.Add(passLG);

        int ind1 = memCondWPs.IndexOf(wp1);
        int ind2 = memCondWPs.IndexOf(wp2);

        int inc = 1;
        int mod = 0;
        bool forward = true;
        if (ind1 > ind2) {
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
        while (currInd != ind2 - mod) {
            passLG.InsertLink(memCondWPs[currInd].myMemLink, destInd, forward, false);
            //passLG.AddLink(memCondWPs[currInd].myMemLink, forward, false);
            currInd += inc;
            destInd++;
            if (currInd < 0)
                break;
        }

    }

    public void Sort(ProgramSemanticController psc) {
        foreach (FunctCont fC2 in functCList)
            fC2.conScore += fC2.Score(psc, false);
    }

    // ANIMATION Functions;
    void Fanner(float lerp) {
        currMemR = Mathf.Lerp(fromMemR, memR, lerp);

        // determine current minimum chordal spacing between functions based on target memR;
        float chordA = 0f;
        if (parentObj.mode == 1)
            chordA = 360f * 5f * Settings.globalScale / ((currMemR - ioDrop) * 2f * Mathf.PI);
        else if (parentObj.mode == 0)
            chordA = 360f / Mathf.Max((float)functCList.Count, 1f);

        // set far left ring;
        Polygon currRing = memRing[0];
        UpdateEdgeRing(currRing, chordA * edgeLength / 360f, lerp, false);
        currRing.transform.localRotation = Quaternion.Lerp(currRing.transform.localRotation, Quaternion.Euler(new Vector3(0f, -chordA * 2.1f * edgeLength * .5f, 0f)), lerp);

        // set all functCs and stack functCs to memR and fan angle;
        int count = 0;
        foreach (FunctCont functC in functCList) {
            if (count > Mathf.CeilToInt((float)functCList.Count * .5f)) {
                // rotate long direction for upper half of functions;
                //Quaternion longRot = Quaternion.Inverse(Quaternion.Euler(new Vector3(0f, fromFanAngles[count], 0f)) * Quaternion.Inverse(Quaternion.Euler(new Vector3(0f, toFanAngles[count], 0f))));
                Quaternion longRot = Quaternion.Inverse(toFanAngles[count]);
                functC.transform.localRotation = Quaternion.Lerp(fromFanAngles[count], longRot, lerp);
            }
            else
                functC.transform.localRotation = Quaternion.Lerp(fromFanAngles[count], toFanAngles[count], lerp);

            count++;
            if (count < functCList.Count) {
                // update ring in between;
                currRing = memRing[count];
                UpdateEdgeRing(currRing, (Quaternion.Angle(functC.transform.localRotation, toFanAngles[count - 1]) - 2.3f * chordA) / 360f, lerp, true);
                currRing.transform.localRotation = toFanAngles[count - 1] * Quaternion.AngleAxis(chordA * 1.2f, transform.up);
            }
        }

        // center membrane;
        if (parentObj.mode == 1)
            transform.localRotation = Quaternion.Lerp(fromMemRot, directedA, lerp);
        else
            transform.localRotation = Quaternion.Lerp(fromMemRot, evenA, lerp);

        // set far right ring;
        currRing = memRing[memRing.Count - 1];
        UpdateEdgeRing(currRing, chordA * edgeLength / 360f, lerp, false);
        currRing.transform.localRotation = toFanAngles[toFanAngles.Length - 1] * Quaternion.AngleAxis(chordA * 1.2f, transform.up);

        // Update intMemWPs;
        UpdateIntMemWPs(chordA);

        if (pub)
            UpdateConduitWPs(); // update conduit to conduit connections as OBJ position is changing;

        //      if (!modeChange)
        UpdateExtWPsAndLGs(lerp);
    }

    public void UpdateExtWPsAndLGs(float lerp) {
        if (!pub)
            foreach (LinkGroup lG in privPubLinkGs)
                if (lG.gameObject.activeInHierarchy)
                    lG.UpdatePrivPubCond();

        if (exp) {
            foreach (LinkGroup lG in memLGs)
                lG.UpdateRouteEnd();

            AlignEscWPs(lerp);
            if (lerp >= 1f)
                SortMemCondWPs(false, true);
            else
                SortMemCondWPs(false, false);
        }
    }

    void AlignEscWPs(float lerp) {
        // realign escape WPs to be parallel with their respective functions;
        float alpha;
        float parAng;

        float tempR = memR;
        if (parentObj.mode == 0)
            tempR = memR - System.Convert.ToInt16(!pub) * 1f * Settings.globalScale;

        foreach (Waypoint escWP in escWPs) {
            if (escWP.escUp) {
                // find the parallel angle of the parent callF's side routingWP -> place WP directly above side routingWP;
                if (escWP.myParentIO.parentFunctCont.exp && escWP.rhs)
                    // Exploding towards RHS;
                    escWP.currChord = Mathf.Lerp(escWP.currChord, escWP.myParentIO.parentFunctCont.posW, lerp);
                else if (escWP.myParentIO.parentFunctCont.exp && !escWP.rhs)
                    // Exploding towards LHS;
                    escWP.currChord = Mathf.Lerp(escWP.currChord, escWP.myParentIO.parentFunctCont.negW, lerp);
                else if (!escWP.myParentIO.parentFunctCont.exp && escWP.rhs)
                    // Collapsing towards RHS;
                    escWP.currChord = Mathf.Lerp(escWP.currChord, 10f * Settings.globalScale, lerp);
                else
                    // Collapsing towards LHS;
                    escWP.currChord = Mathf.Lerp(escWP.currChord, -10f * Settings.globalScale, lerp);

                parAng = Mathf.Atan2(escWP.currChord, currMemR) * 180f / Mathf.PI;

                if (this == escWP.myParentIO.parentFunctCont.parentMem)
                    // esc and parent are on same mem -> adjust to current angle of parentFC ->;
                    alpha = (escWP.myParentIO.parentFunctCont.transform.localEulerAngles.y + parAng) * Mathf.PI / 180f;
                else {
                    // esc is on pub and parent is on priv -> factor in angle diff between membranes;
                    float memDiff = transform.eulerAngles.y - escWP.myParentIO.parentFunctCont.parentMem.transform.eulerAngles.y;
                    alpha = (escWP.myParentIO.parentFunctCont.transform.localEulerAngles.y + parAng - memDiff) * Mathf.PI / 180f;
                }
                escWP.MoveTo(new Vector3(currMemR * Mathf.Sin(alpha), 0f, currMemR * Mathf.Cos(alpha)));
            }
            else {
                // drop wp straigt down to lower mem/nuc;
                float lerpRat;
                if (!escWP.toNuc) // mem to mem;
                    lerpRat = parentObj.privMem.currMemR / Vector3.Distance(parentObj.transform.position, escWP.myParentIO.transform.position);
                else // mem to nuc;
                    lerpRat = (parentObj.nucleus.nucR + 9f * Settings.globalScale) / Vector3.Distance(parentObj.transform.position, escWP.myParentIO.transform.position);
                escWP.MoveToPos(Vector3.Lerp(parentObj.transform.position, escWP.myParentIO.transform.position, lerpRat));
            }

            // update links (WPs aren't necessarily moving so they won't automatically update refLinks);
            if (escWP.myTipGroup) {
                escWP.myTipGroup.transform.position = escWP.transform.position;
                foreach (Transform child in escWP.myTipGroup.transform)
                    if (child.GetComponent<Waypoint>()) {
                        Waypoint childWP = child.GetComponent<Waypoint>();
                        foreach (Link refL in childWP.refLinks)
                            if (refL.gameObject.activeInHierarchy)
                                refL.UpdateLink(true);
                    }
            }
        }
    }

    // REFERENCE Functions;
    public void SetFanDeltas() {
        // not optimized yet - need to determine optimal spacing based on memR;
        // Set expanded fan angles for animation reference;        
        expFanDeltas = new float[functCList.Count - 1];

        // probably should fully explode...duh;
        foreach (FunctCont fC in functCList)
            fC.Explode(true, false, true, null);
        memR = GetLFunctH();

        FunctCont fC1 = functCList[0];
        fC1.transform.localEulerAngles = Vector3.zero;
        fC1.ioFunct.transform.localPosition = new Vector3(0f, 0f, memR - ioDrop);

        FunctCont fC2;
        float minAlpha = Mathf.Atan(minExpSpace / memR) * 180f / Mathf.PI;

        for (int ii = 0; ii < functCList.Count - 1; ii++) {
            fC1 = functCList[ii];
            fC2 = functCList[ii + 1];

            // space fC's at final position and determine if they are colliding with neighbors -> space incrementally;
            fC2.ioFunct.transform.localPosition = new Vector3(0f, 0f, memR - ioDrop);

            fC2.transform.rotation = fC1.transform.rotation;
            fC2.transform.Rotate(Vector3.up * minAlpha);

            // space incrementally;
            int subCount = 0;
            while (Collision(fC2, fC1)) {
                fC2.transform.Rotate(Vector3.up * 5f);
                subCount++;
                if (subCount > 20)
                    break; // infinite loop protection;
            }
            fC2.transform.Rotate(Vector3.up * 5f);
            expFanDeltas[ii] = Quaternion.Angle(fC2.transform.localRotation, fC1.transform.localRotation);

        }
        changed = false;

        // reset all rotational positions;
        int count = 0;
        foreach (FunctCont fC in functCList) {
            fC.Explode(false, false, true, null);
            fC.transform.localEulerAngles = new Vector3(0f, minAlpha * count, 0f);
            count++;
        }

    }

    void SetFromToFanAngles() {
        // set current rotation values;
        fromFanAngles = new Quaternion[functCList.Count];
        int count = 0;
        foreach (FunctCont fC in functCList) {
            fromFanAngles[count] = fC.transform.localRotation;
            count++;
        }

        // init new list;
        toFanAngles = new Quaternion[expFanDeltas.Length + 1];
        toFanAngles[0] = Quaternion.identity;

        // check parent obj mode -> set minimum angular distance between functions;
        float minAlpha = 0f;
        if (parentObj.mode == 1)
            minAlpha = Mathf.Atan2(minExpSpace, memR) * 180f / Mathf.PI; // directed;
        else if (parentObj.mode == 0)
            minAlpha = 360f / (float)(expFanDeltas.Length + 1); // fan;

        // set final fan angles for animation reference;
        float sum = 0f;
        for (int ii = 1; ii < toFanAngles.Length; ii++) {
            if (!functCList[ii].exp && !functCList[ii - 1].exp) {
                // fully collapsed neighbor functions;
                toFanAngles[ii] = Quaternion.AngleAxis(minAlpha + sum, transform.up);
                sum += minAlpha;
            }
            else if (functCList[ii].exp && functCList[ii - 1].exp) {
                // fully exploded neighbor functions;
                sum += (expFanDeltas[ii - 1] / (2f * Mathf.PI * memR)) * 360f;
                toFanAngles[ii] = Quaternion.AngleAxis(sum, transform.up);
            }
            else {
                // set to max of minAlpha and left/right side of neighbor function;
                if (functCList[ii].exp && !functCList[ii - 1].exp)
                    sum += Mathf.Max(minAlpha, Mathf.Atan2(Mathf.Abs(functCList[ii].negW) + 10f * Settings.globalScale, memR) * 180f / Mathf.PI);
                else if (!functCList[ii].exp && functCList[ii - 1].exp)
                    sum += Mathf.Max(minAlpha, Mathf.Atan2(Mathf.Abs(functCList[ii - 1].posW) + 10f * Settings.globalScale, memR) * 180f / Mathf.PI);

                toFanAngles[ii] = Quaternion.AngleAxis(sum, transform.up);
            }
        }

    }

    float CenterAng() {
        if (parentObj.mode == 1) {
            float testAng = 0f;
            foreach (FunctCont fC in functCList)
                if (fC.transform.localEulerAngles.y > testAng)
                    testAng = fC.transform.localEulerAngles.y;

            return testAng * .5f;
        }
        return 0;
    }

    public bool AllCollapsed() {
        // determine if all fC's in membrane are currently collapsed;
        foreach (FunctCont fC in functCList)
            if (fC.exp)
                return false;
        return true;
    }

    bool Collision(FunctCont functCont1, FunctCont functCont2) {
        // checks custom collision;
        if (!functCont1.exp && !functCont2.exp)
            return functCont1.ioFunct.boundingBox.Collides(functCont2.ioFunct.boundingBox);

        foreach (Monad funct1 in functCont1.monadList)
            if (funct1.boundingBox)
                if (funct1.boundingBox.gameObject.activeInHierarchy) {
                    BoundingBox bb1 = (BoundingBox)funct1.boundingBox.GetComponent<BoundingBox>();
                    foreach (Monad funct2 in functCont2.monadList)
                        if (funct2.boundingBox)
                            if (funct2.boundingBox.gameObject.activeInHierarchy) {
                                BoundingBox bb2 = (BoundingBox)funct2.boundingBox.GetComponent<BoundingBox>();
                                if (bb1.Collides(bb2))
                                    return true;
                            }
                }

        return false;
    }

    public float GetLFunctH() {
        // find tallest functionC;
        if (!pub && functCList.Count == 0)
            return minExpR - memExpPad * .5f; // return minR with memPad cancelled out as result of pubMem inquiry about empty privMem;

        if (pub)
            minExpR = parentObj.privMem.GetLFunctH() + memExpPad; // default pubMin starts at priv mem radius;            

        float largest = minExpR + parentObj.nucleus.nucR;

        float test;
        foreach (FunctCont functC in functCList)
            if (functC.exp) {
                test = functC.GetFCH() + minExpR;
                if (test > largest)
                    largest = test;
            }

        return largest;

    }

    void SortMemCondWPs(bool doLGSwaps, bool doReRoute) {
        Waypoint wp1;
        Waypoint wp2;
        float a1;
        float a2;

        if (doReRoute)
            foreach (LinkGroup lG in memLGs)
                lG.ClearLG();

        for (int ii = 0; ii < memCondWPs.Count - 1; ii++) {
            wp1 = memCondWPs[ii];
            wp2 = memCondWPs[ii + 1];

            a1 = Mathf.Atan2(wp1.transform.localPosition.z, wp1.transform.localPosition.x);
            a2 = Mathf.Atan2(wp2.transform.localPosition.z, wp2.transform.localPosition.x);

            if (a1 > a2) {
                if (doLGSwaps) {
                    // swap linkGroups asc. with wps;
                    if (ii > 0)
                        wp1.myMemLink.SwapLinkGs(wp2.myMemLink, memCondWPs[ii - 1].myMemLink);
                    else
                        wp1.myMemLink.SwapLinkGs(wp2.myMemLink, null);
                }

                // swap positions of WPs;
                memCondWPs[ii] = wp2;
                memCondWPs[ii + 1] = wp1;

                if (ii < memCondWPs.Count - 2) {
                    wp1.myMemLink.To = memCondWPs[ii + 2];
                    if (wp1.myMemLink.gameObject.activeInHierarchy)
                        wp1.myMemLink.UpdateLink(false);
                }
                else {
                    // extreme end is hidden;
                    wp1.myMemLink.To = wp2;
                    wp1.myMemLink.Show(false, false);
                }
                wp2.myMemLink.To = wp1;
                if (wp2.myMemLink.gameObject.activeInHierarchy)
                    wp2.myMemLink.UpdateLink(false);

                if (ii > 0) {
                    memCondWPs[ii - 1].myMemLink.To = wp2;
                    ii -= 2;
                }
            }
            else {
                wp1.myMemLink.To = wp2;
                if (wp1.myMemLink.gameObject.activeInHierarchy)
                    wp1.myMemLink.UpdateLink(false);
                if (ii == memCondWPs.Count - 2) {
                    // extreme end is hidden;
                    wp2.myMemLink.To = wp1;
                    wp2.myMemLink.Show(false, false);
                }
            }
        }

        if (doReRoute)
            foreach (LinkGroup lG in memLGs)
                lG.LinkCallToIO(lG.caller, lG.receiverIO);

    }

    public bool ForRev(Waypoint wp1, Waypoint wp2) {
        // determine if path from wp1 to wp2 goes "forward" through circleLinks or "reverse";
        if (memCondWPs.IndexOf(wp1) > memCondWPs.IndexOf(wp2))
            return true;
        return false;
    }

    // UPDATE Functions;
    public void UpdateIntMemWPs(float chordA) {
        float pad = chordA * 3f * Mathf.PI / 180f;
        if (pub) {
            // place intObWPs at edges of pub membrane;
            intMemLWP.MoveTo(new Vector3(currMemR * Mathf.Sin(-pad), 0f, currMemR * Mathf.Cos(-pad)));
            intMemRWP.MoveTo(new Vector3(currMemR * Mathf.Sin(toFanAngles[toFanAngles.Length - 1].eulerAngles.y * Mathf.PI / 180f + pad), 0f, currMemR * Mathf.Cos(toFanAngles[toFanAngles.Length - 1].eulerAngles.y * Mathf.PI / 180f + pad)));
        }
        else {
            intMemLWP.MoveToPos(Vector3.Lerp(parentObj.transform.position, parentObj.pubMem.intMemLWP.transform.position, currMemR / parentObj.pubMem.currMemR));
            intMemRWP.MoveToPos(Vector3.Lerp(parentObj.transform.position, parentObj.pubMem.intMemRWP.transform.position, currMemR / parentObj.pubMem.currMemR));
        }
    }

    public void UpdateConduitWPs() {
        // center all conduit WPs between two OBJs and space at memR;
        float d;
        foreach (Waypoint intObWP in intObWPs) {
            if (intObWP.myObj) {
                // OBJ to OBJ link;
                UpdateConduitWP(intObWP);
                intObWP.pairCond.parentMem.UpdateConduitWP(intObWP.pairCond);
            }
            else {
                // ObjGroup central point;
                d = currMemR / Vector3.Distance(transform.position, parentObj.parentObjGroup.centerWP.transform.position);
                intObWP.MoveToPos(Vector3.Lerp(transform.position, parentObj.parentObjGroup.centerWP.transform.position, d));
            }
        }
    }

    void UpdateConduitWP(Waypoint intObWP) {
        // center pass intObWP on line between centers of two OBJs and lerp to parent OBJ public mem radius;
        float d = currMemR / Vector3.Distance(parentObj.transform.position, intObWP.myObj.transform.position);
        intObWP.MoveToPos(Vector3.Lerp(parentObj.transform.position, intObWP.myObj.transform.position, d));

    }

    void UpdateEdgeRing(Polygon currRing, float prct, float lerp, bool thick) {
        currRing.curPrct = Mathf.Lerp(currRing.curPrct, prct, lerp);
        currRing.curR = Mathf.Lerp(currRing.curR, memR - ioDrop, lerp);
        if (!currRing.gameObject.activeInHierarchy)
            return;

        float th = 0f;
        if (exp)
            th = Mathf.Lerp(smallTh, ringTh, lerp);
        else
            th = Mathf.Lerp(ringTh, smallTh, lerp);

        if (thick)
            currRing.DrawRing(currRing.curR + .5f * th, currRing.curR - .5f * th, currRing.curPrct, 0f);
        else
            currRing.DrawRing(currRing.curR + .5f * th, currRing.curR - 0f * th, currRing.curPrct, 0f);
    }

}