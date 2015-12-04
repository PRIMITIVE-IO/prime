using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public abstract class Monad : GraphicalController {

    public Monad returnTo; // the destination for the return value (parent function);
    public Waypoint returnWP;
    public List<Waypoint> inputWPs = new List<Waypoint>(); // list of input waypoints (from top -> down);
    public List<Monad> inputs = new List<Monad>();
    // Outside function;
    //public LinkContainer returnLink; // slot for return link if it is needed;
    public List<LinkContainer> returnLinks = new List<LinkContainer>(); // slot for return link if it is needed;

    public Waypoint returnToWP; // Waypoint that function is mounted to;
    public IOFunct ioFunct; // top io function;

    public Vector3 localHomePos = Vector3.zero;
    public bool baseF;
    public bool multStack = false;
    protected float wayH = .3f;
    public bool shown = true;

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
    List<Bounds> boundList;
    int totalC = 0;

    // ACTION Functions;
    public void AttachTo(Waypoint wp) {
        // Attach function to return and wp;
        returnToWP = wp;
        returnTo = wp.parent;
        transform.parent = returnTo.transform;
        transform.localPosition = returnToWP.transform.localPosition;
        transform.localEulerAngles = Vector3.zero;

        if (returnTo.GetComponent<Function>())
            returnTo.GetComponent<Function>().inputs.Add(this);

        if ((returnTo.name == "ADD" || returnTo.name == "MULT") && returnTo.inputWPs.IndexOf(wp) == 0 && !multStack) {
            // parathentical shift;
            LinkContainer shiftLink = Items.NewLinkContainer(baseF);
            transform.Translate(Vector3.left * 15f);
            transform.Translate(Vector3.back * 7.5f);

            shiftLink.LinkAB(returnWP, wp);
        }


        transform.Translate(Vector3.down * wayH); // drop function down from WP level;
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
        // Show or hide all objects;
        shown = passShow;
    }

    public virtual void AddWaypoint(Waypoint passWay, Vector3 position, string wayType) {
        passWay.transform.parent = transform;
        passWay.transform.localPosition = position;
        passWay.transform.Translate(Vector3.up * wayH);  // raise WP up from function level to WP level;

        switch (wayType) {
            case "I":
                inputWPs.Add(passWay);
                break;
            case "U":
                returnWP = passWay;
                break;
            default:
                break;
        }

        passWay.parFunct = true;
        passWay.homePos = passWay.transform.localPosition; // set reference position;
        passWay.type = wayType;
        passWay.parent = this;
    }

    public void MoveToLocal(Vector3 localPos) {
        transform.localPosition = localPos;
        UpdateAllWPs();
    }

    public void MoveToGlobal(Vector3 pos) {
        transform.position = pos;
        UpdateAllWPs();
    }

    void UpdateAllWPs() {
        if (returnWP)
            returnWP.UpdateAllLinks();
        foreach (Waypoint wp in inputWPs)
            wp.UpdateAllLinks();
    }

    // EXPLODE Functions;
    public void Explode(bool passExp, int passCD) {
        exp = passExp;
        currCD = passCD;
        if (passCD > 0)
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

    // BOUNDS Functions;
    public virtual void GetBoundingBox() {
        // get bounding box of function AFTER all sub GOs have been initialized;
        boundingBox = Items.NewBoundingBox();
        Bounds bounds = GetBounds();
        boundingBox.transform.position = bounds.center;
        boundingBox.transform.localScale = bounds.size;
        boundingBox.transform.parent = transform;
        boundingBox.transform.localRotation = Quaternion.Euler(Vector3.zero);
        boundingBox.rend.enabled = false;
    }

    Bounds GetBounds() {
        // only get bounds once at Awake();
        // save orientation values;
        Quaternion curr = transform.rotation;
        transform.rotation = Quaternion.Euler(Vector3.zero);

        // First find a center for bounds;
        totalC = 0;
        Vector3 center = AttackCenter(transform);
        center /= totalC; //center is average center of children

        //calculate the bounds by creating a zero sized 'Bounds' at center; 
        Bounds bounds = new Bounds(center, Vector3.zero);
        boundList = new List<Bounds>();
        AttackBounds(transform, boundList);
        foreach (Bounds tB in boundList)
            bounds.Encapsulate(tB);

        // reset orientation;
        transform.rotation = curr;
        return bounds;
    }

    Vector3 AttackCenter(Transform passT) {
        // Recursively find center of all sub objects and sum together;
        Vector3 returnV = Vector3.zero;
        if (passT.tag == "POLYGON" || passT.tag == "RING") {
            totalC++;
            returnV = passT.GetComponent<Renderer>().bounds.center;
        }
        else if (passT.childCount > 0) {
            foreach (Transform child in passT.transform) {
                if (child.tag != "LINK" && child.tag != "FUNCT" && child.tag != "WAYPOINT" && child.tag != "TEXT")
                    returnV += AttackCenter(child);
            }
        }
        return returnV;
    }

    void AttackBounds(Transform passT, List<Bounds> passBounds) {
        // Recursively find all bounds -> sum together list;
        if (passT.tag == "POLYGON" || passT.tag == "RING")
            passBounds.Add(passT.GetComponent<Renderer>().bounds);
        else if (passT.childCount > 0) {
            foreach (Transform child in passT.transform) {
                if (child.tag != "LINK" && child.tag != "FUNCT" && child.tag != "WAYPOINT" && child.tag != "TEXT")
                    AttackBounds(child, passBounds);
            }
        }
    }

    // REFERENCE Functions;
    public virtual IOFunct GetIOFunct() {
        return new IOFunct();
    }

    public int GetLongestRoute() {
        if (returnToWP) {
            if (returnToWP.parent.name == "IO")
                return 1;
        }
        if (returnWP == null)
            return 1;

        if (returnWP.mySendLinks.Count > 0) {
            int[] lengthArr = new int[returnWP.mySendLinks.Count];
            for (int ii = 0; ii < returnWP.mySendLinks.Count; ii++)
                lengthArr[ii] = returnWP.mySendLinks[ii].endWP.parent.GetLongestRoute() + 1;
            return Mathf.Max(lengthArr);
        }
        else if (returnTo)
            return returnTo.GetLongestRoute() + 1;

        return 1;
    }

}