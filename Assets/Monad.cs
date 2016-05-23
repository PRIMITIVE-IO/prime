using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public abstract class Monad : GraphicalController {

    public Waypoint returnWP;
    public List<Waypoint> inputWPs = new List<Waypoint>(); // list of input waypoints (from top -> down);
    public GameObject wpsAndLinksGO;

    // Outside function;
    //public LinkContainer returnLink; // slot for return link if it is needed;

    public Waypoint returnToWP; // Waypoint that function is mounted to;
    public IOGC ioFunct; // top io function;
    public List<LinkGroup> myReturnLGs = new List<LinkGroup>();
    public List<LinkGroup> mySendLGs = new List<LinkGroup>();

    public Vector3 localHomePos;
    public bool shifted = false;
    public bool baseF;
    public bool multStack = false;
    protected float wayH = .3f * Settings.globalScale;

    // State vars;
    public bool exp = true;

    // Bounds computation;
    public BoundingBox boundingBox;

    public virtual void Build() {
        wpsAndLinksGO = new GameObject();
        wpsAndLinksGO.name = "WaypointsAndLinks";
        wpsAndLinksGO.transform.SetParent(transform, false);
    }

    protected virtual void BuildWPsAndLinks() {
        // overriden;
    }

    // ACTION Functions;
    public void AttachTo(Waypoint wp) {
        // Attach monad to parent at wp that is returned to;
        returnToWP = wp;
        transform.localPosition = new Vector3(returnToWP.transform.localPosition.x, 0f, returnToWP.transform.localPosition.z);

        if (transform.parent.GetComponent<ExprListGC>()) {
            if (transform.parent.GetComponent<ExprListGC>().backType == 2) {
                if (GetComponent<ExprListGC>() && transform.parent.GetComponent<ExprListGC>().inputWPs.IndexOf(wp) == 0 && !multStack) {
                    // parathentical shift - attach point is top of back 2 expression;
                    shifted = true;
                    transform.Translate(Vector3.left * 15f * Settings.globalScale);
                    transform.Translate(Vector3.back * 7.5f * Settings.globalScale);

                    // shift link;
                    transform.parent.GetComponent<ExprListGC>().shiftLinks[0].To = returnWP;
                    returnWP.myReceiveLink = transform.parent.GetComponent<ExprListGC>().shiftLinks[0];
                    returnWP.mySendLinks.Add(transform.parent.GetComponent<ExprListGC>().shiftLinks[0]);
                }
                else {
                    returnToWP.Show(false, false, false);
                    Destroy(returnToWP.point);
                    returnToWP.point = null;
                }
            }
            else {
                if (transform.parent.GetComponent<CompGC>() && returnWP) {
                    // link to Comp internal link;
                    returnWP.myReceiveLink = returnToWP.myReceiveLink;
                    returnToWP.myReceiveLink.To = returnWP;
                }
                returnToWP.Show(false, false, false);
                Destroy(returnToWP.point);
                returnToWP.point = null;
            }
        }

        // ensure that zero argument calls are not linked (they are not drawn);
        bool doo = true;
        if (GetComponent<CallSC>())
            doo = !GetComponent<CallSC>().Children[0].GetComponent<ExprVarSC>().zeroArg;

        if (GetComponent<ExprSC>() && returnWP) {
            if (doo && returnWP.myReceiveLink) {
                // Thread Up;
                LinkGroup sendReceiveLG = Items.NewLinkGroup("LinkGroup:Internal");
                sendReceiveLG.transform.SetParent(ioFunct.parentFDGC.transform, false);
                sendReceiveLG.routeSeq.Add(returnWP);
                myReturnLGs.Add(sendReceiveLG);
                ThreadUp(sendReceiveLG, returnToWP);
            }
        }

        if (doo && GetComponent<CallGC>()) {
            CallGC callF = GetComponent<CallGC>();
            FunctionDeclGC parentFC = ioFunct.parentFDGC;
            callF.escLink1.transform.SetParent(parentFC.transform, true);
            callF.escLink2.transform.SetParent(parentFC.transform, true);
            callF.escLink1.detached = true;
            callF.escLink2.detached = true;
            callF.escLink1.Show(false, false);
            callF.escLink2.Show(false, false);
        }

        // set references;
        localHomePos = transform.localPosition;
        wp.childFunct = this;
    }

    public void Detach() {

    }

    public virtual void AutoDestroy() {
        // destroy function -> clear all lists;                
        StopAllCoroutines();
        inputWPs.Clear();
        //routingWPs.Clear();
        //varList.Clear();
        ioFunct.parentFDGC.monadList.Remove(this);
        Destroy(gameObject);
    }

    public virtual void Show(bool passShow) {
        if (GetComponent<CallSC>())
            if (GetComponent<CallSC>().Children[0].GetComponent<ExprVarSC>().zeroArg)
                return;

        // Show or hide all objects;
        shown = passShow;
        foreach (Waypoint wp in inputWPs)
            wp.Show(passShow, false, false);

    }

    public virtual void AddWaypoint(Waypoint passWay, Vector3 position, string wayType) {
        passWay.transform.SetParent(wpsAndLinksGO.transform, false);
        passWay.transform.localPosition = position;
        passWay.transform.Translate(Vector3.up * wayH);  // raise WP up from function level to WP level;

        if (wayType == "I")
            inputWPs.Add(passWay);
        else if (wayType == "U")
            returnWP = passWay;

        passWay.parFunct = true;
        passWay.homePos = passWay.transform.localPosition; // set reference position;
        passWay.type = wayType;
        passWay.parent = this;
    }

    public void ThreadUp(LinkGroup passLG, Waypoint wp) {
        if (wp.myReceiveLink == null)
            return;

        passLG.AddLink(wp.myReceiveLink, false, true);
        ThreadUp(passLG, wp.myReceiveLink.From);
    }

    // EXPLODE Functions;
    public void Explode(bool passExp, Animation anim) {
        exp = passExp;
        if (anim != null)
            anim.lerperList.Add(Exploder);
        else
            Exploder(1f);

    }

    public virtual void Exploder(float lerp) {
        // either move function to "home position" in overall function / or local zero;        
        foreach (Waypoint inpWP in inputWPs) {
            if (exp)
                inpWP.MoveTo(Vector3.Lerp(Vector3.zero, inpWP.homePos, lerp));
            else
                inpWP.MoveTo(Vector3.Lerp(inpWP.homePos, Vector3.zero, lerp));
        }

    }

    // REFERENCE Functions;
    public int GetLongestRoute() {
        //FUBAR;
        if (returnToWP) {
            if (returnToWP.parent.name == "IO")
                return 1;
        }
        else
            return 1;

        if (GetComponent<ExprListGC>()) {
            ExprListGC tempF = GetComponent<ExprListGC>();
            if (tempF.myReturnLGs.Count > 0) {
                int[] lengthArr = new int[tempF.myReturnLGs.Count];
                for (int ii = 0; ii < tempF.myReturnLGs.Count; ii++)
                    lengthArr[ii] = tempF.transform.parent.GetComponent<Monad>().GetLongestRoute() + 1; // this is not correct;
                return Mathf.Max(lengthArr);
            }
        }

        if (transform.parent)
            return transform.parent.GetComponent<Monad>().GetLongestRoute() + 1;

        return 1;
    }

    public Waypoint InputWPByName(string n) {
        foreach (Waypoint wp in inputWPs) {
            if (wp.name == n)
                return wp;
        }
        return null;
    }
}