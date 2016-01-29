using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public abstract class Monad : GraphicalController {

    public Monad returnTo; // the destination for the return value (parent function);
    public Waypoint returnWP;
    public List<Waypoint> inputWPs = new List<Waypoint>(); // list of input waypoints (from top -> down);

    // Outside function;
    //public LinkContainer returnLink; // slot for return link if it is needed;

    public Waypoint returnToWP; // Waypoint that function is mounted to;
    public IOFunct ioFunct; // top io function;
    public List<LinkGroup> myReturnLGs = new List<LinkGroup>();
    public List<LinkGroup> mySendLGs = new List<LinkGroup>();

    public Vector3 localHomePos;
    public bool shifted = false;
    public bool baseF;
    public bool multStack = false;
    protected float wayH = .3f * Settings.globalScale;
    public bool varexpr2 = false;

    // Explode vars;
    Coroutine Exploding;
    protected float currLerp = 0f;
    int currCD = 0;
    bool pauseExp;
    float pauseLerp;
    int pauseCD;
    public bool exp = true;

    // Bounds computation;
    public BoundingBox boundingBox;

    // ACTION Functions;
    public void AttachTo(Waypoint wp) {
        // Attach function to return and wp;
        returnToWP = wp;
        returnTo = wp.parent;
        transform.SetParent(returnTo.transform, false);
        transform.localPosition = new Vector3(returnToWP.transform.localPosition.x, 0f, returnToWP.transform.localPosition.z);
        transform.localEulerAngles = Vector3.zero;

        if (returnTo.name == "ADD" || returnTo.name == "SUB" || returnTo.name == "MULT" || returnTo.name == "MOD") {
            if (GetComponent<Function>() && returnTo.inputWPs.IndexOf(wp) == 0 && !multStack) {
                // parathentical shift;
                shifted = true;
                transform.Translate(Vector3.left * 15f * Settings.globalScale);
                transform.Translate(Vector3.back * 7.5f * Settings.globalScale);

                returnTo.GetComponent<Function>().shiftLinks[0].To = returnWP;

                returnWP.myReceiveLink = returnTo.GetComponent<Function>().shiftLinks[0];
                returnWP.mySendLinks.Add(returnTo.GetComponent<Function>().shiftLinks[0]);
            }
            else
                transform.Translate(Vector3.up * .1f * Settings.globalScale); // drop function down from WP level;

        }
        else if (returnTo.name == "COMP") {
            returnWP.myReceiveLink = returnToWP.myReceiveLink;
            returnToWP.myReceiveLink.To = returnWP;

            if (returnTo.inputWPs.IndexOf(returnToWP) < 2)
                transform.Translate(Vector3.up * .1f * Settings.globalScale); // drop function down from WP level;
        }

        if (returnWP.myReceiveLink && name != "varexpr2") {
            // Thread Up;
            LinkGroup sendReceiveLG = Items.NewLinkGroup("LinkGroup:Internal");
            sendReceiveLG.transform.SetParent(transform, false);
            sendReceiveLG.routeSeq.Add(returnWP);
            myReturnLGs.Add(sendReceiveLG);
            ThreadUp(sendReceiveLG, returnToWP);
        }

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
        GetIOFunct().parentFunctCont.monadList.Remove(this);
        Destroy(gameObject);
    }

    public virtual void Show(bool passShow) {
        if (varexpr2)
            return;

        // Show or hide all objects;
        shown = passShow;
        foreach (Waypoint wp in inputWPs)
            wp.Show(passShow, false, false);

    }

    public virtual void AddWaypoint(Waypoint passWay, Vector3 position, string wayType) {
        passWay.transform.parent = transform;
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

    public void Thread2(LinkGroup lg) {
        // thread link up through waypoints in each parent function until top IO reached;
        // always add next WP to position 1 as thread is moving from end -> start;
        if (GetComponent<IOFunct>()) {
            lg.InsertLink(GetComponent<IOFunct>().internalLinks[0], 1, true, false);
            return;
        }
        else if (GetComponent<CompFunct>()) {
            int wayIndx = inputWPs.IndexOf(lg.links[1].To);
            CompFunct tempComp = GetComponent<CompFunct>();
            if (wayIndx == 0 || wayIndx == 2) {
                //LHS link needs to go through LHS path and then to 0;
                if (wayIndx == 0)
                    lg.InsertLink(tempComp.internalLinks[2], 1, true, false);
                else
                    lg.InsertLink(tempComp.internalLinks[3], 1, true, false);
                lg.InsertLink(tempComp.internalLinks[0], 1, true, false);
            }
            else if (wayIndx == 1 || wayIndx == 3) {
                //RHS link needs to go through RHS path and then to 0;
                if (wayIndx == 1)
                    lg.InsertLink(tempComp.internalLinks[4], 1, true, false);
                else
                    lg.InsertLink(tempComp.internalLinks[5], 1, true, false);
                lg.InsertLink(tempComp.internalLinks[1], 1, true, false);
            }
        }
        else if (GetComponent<CompFunct>()) {

        }

        if (GetComponent<CallFunct>() || GetComponent<AddFunct>() || GetComponent<SubFunct>() || GetComponent<MultFunct>() || GetComponent<ModFunct>())
            lg.InsertLink(GetComponent<Function>().internalLinks[0], 1, true, false);

        // add next waypoint up that link is landing on;
        if (returnTo)
            returnTo.Thread2(lg);

    }

    // EXPLODE Functions;
    public void Explode(bool passExp, int passCD) {
        exp = passExp;
        currCD = passCD;
        if (passCD > 0 && gameObject.activeInHierarchy)
            Exploding = StartCoroutine(IExplode(passCD));
        else
            Exploder(1f);
    }

    IEnumerator IExplode(int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            currCD = ii;
            Exploder(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        Exploding = null;

        // on complete;
        Exploder(1f);
    }

    protected virtual void Exploder(float lerp) {
        currLerp = lerp;

        // either move function to "home position" in overall function / or local zero;        
        foreach (Waypoint inpWP in inputWPs) {
            if (exp)
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, inpWP.homePos, lerp));
            else
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, Vector3.zero, lerp));
        }

    }

    public void PauseExplode() {
        if (Exploding != null)
            StopCoroutine(Exploding);

        pauseExp = exp;
        pauseCD = currCD;
        pauseLerp = currLerp;
    }

    public void ResumeExplode() {
        Explode(!pauseExp, 0);
        exp = pauseExp;
        Exploder(pauseLerp);
        Explode(pauseExp, pauseCD);
    }

    // REFERENCE Functions;
    public virtual void GetBoundingBox() {

    }

    public virtual IOFunct GetIOFunct() {
        return new IOFunct();
    }

    public int GetLongestRoute() {
        //FUBAR;
        if (returnToWP) {
            if (returnToWP.parent.name == "IO")
                return 1;
        }
        else
            return 1;

        if (GetComponent<Function>()) {
            Function tempF = GetComponent<Function>();
            if (tempF.myReturnLGs.Count > 0) {
                int[] lengthArr = new int[tempF.myReturnLGs.Count];
                for (int ii = 0; ii < tempF.myReturnLGs.Count; ii++)
                    lengthArr[ii] = tempF.returnTo.GetLongestRoute() + 1; // this is not correct;
                return Mathf.Max(lengthArr);
            }
        }

        if (returnTo)
            return returnTo.GetLongestRoute() + 1;

        return 1;
    }

    public Waypoint InputWPByName(string n) {
        foreach (var wp in inputWPs) {
            if (wp.name == n)
                return wp;
        }
        return null;
    }
}