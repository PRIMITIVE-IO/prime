using System.Collections.Generic;
using Function;
using Items;
using Links;
using UnityEngine;

public abstract class Monad : GraphicalController
{
    public Waypoint returnWP;
    public List<Waypoint> inputWPs = new(); // list of input waypoints (from top -> down);
    public GameObject wpsAndLinksGO;

    // Outside function;
    //public LinkContainer returnLink; // slot for return link if it is needed;

    public Waypoint returnToWP; // Waypoint that function is mounted to;
    public IOGC ioFunct; // top io function;
    public List<LinkGroup> myReturnLGs = new();
    public List<LinkGroup> mySendLGs = new();

    public Vector3 localHomePos;
    public bool shifted;
    public bool baseF;
    public bool multStack;
    protected float wayH = .3f * Settings.globalScale;

    // State vars;
    public bool exp = true;
    bool attached;

    // Bounds computation;
    public BoundingBox boundingBox;

    public virtual void Build()
    {
        wpsAndLinksGO = new GameObject
        {
            name = "WaypointsAndLinks"
        };
        wpsAndLinksGO.transform.SetParent(transform, false);
    }

    public virtual void Dstroy()
    {
        Destroy(wpsAndLinksGO);
        wpsAndLinksGO = null;


        returnWP.Dstroy();
        foreach (Waypoint inpWP in inputWPs)
            inpWP.Dstroy();
    }

    protected virtual void BuildWPsAndLinks()
    {
        // overriden;
    }

    // ACTION Functions;
    public void AttachTo(Waypoint wp)
    {
        // Attach monad to parent at wp that is returned to;        
        returnToWP = wp;
        if (!attached)
            transform.localPosition = new Vector3(returnToWP.transform.localPosition.x, 0f,
                returnToWP.transform.localPosition.z);
        else
            transform.localPosition = localHomePos;

        if (transform.parent.GetComponent<ExprListGC>())
        {
            if (transform.parent.GetComponent<ExprListGC>().backType == 2)
            {
                if (GetComponent<ExprListGC>() &&
                    transform.parent.GetComponent<ExprListGC>().inputWPs.IndexOf(wp) == 0 && !multStack)
                {
                    // parathentical shift - attach point is top of back 2 expression;
                    if (!attached)
                    {
                        shifted = true;
                        transform.Translate(Vector3.left * 15f * Settings.globalScale);
                        transform.Translate(Vector3.back * 7.5f * Settings.globalScale);
                    }

                    // shift link;
                    transform.parent.GetComponent<ExprListGC>().shiftLinks[0].To = returnWP;
                }
                else
                    returnToWP.Dstroy();
            }
            else
                returnToWP.Dstroy();
        }

        // set references;
        if (!attached)
            localHomePos = transform.localPosition;
        wp.childFunct = this;

        attached = true;
    }

    public void Detach()
    {
    }

    public virtual void AutoDestroy()
    {
        // destroy function -> clear all lists;                
        StopAllCoroutines();
        inputWPs.Clear();
        //routingWPs.Clear();
        //varList.Clear();
        ioFunct.parentFDGC.monadList.Remove(this);
        Destroy(gameObject);
    }

    public virtual void AddWaypoint(Waypoint passWay, Vector3 position, string wayType)
    {
        passWay.transform.SetParent(wpsAndLinksGO.transform, false);
        passWay.transform.localPosition = position;
        passWay.transform.Translate(Vector3.up * wayH); // raise WP up from function level to WP level;

        if (wayType == "I")
            inputWPs.Add(passWay);
        else if (wayType == "U")
            returnWP = passWay;

        passWay.homePos = passWay.transform.localPosition; // set reference position;
    }

    public void ThreadUp(LinkGroup passLG, Waypoint wp)
    {
        if (wp.myReceiveLinks.Count == 0)
            return;

        passLG.AddLink(wp.myReceiveLinks[0], false, true);
        ThreadUp(passLG, wp.myReceiveLinks[0].From);
    }

    // EXPLODE Functions;
    public void Explode(bool passExp, Animation anim)
    {
        exp = passExp;
        if (anim != null)
            anim.lerperList.Add(Exploder);
        else
            Exploder(1f);
    }

    public virtual void Exploder(float lerp)
    {
        // either move function to "home position" in overall function / or local zero;        
        foreach (Waypoint inpWP in inputWPs)
        {
            if (exp)
                inpWP.MoveTo(Vector3.Lerp(Vector3.zero, inpWP.homePos, lerp));
            else
                inpWP.MoveTo(Vector3.Lerp(inpWP.homePos, Vector3.zero, lerp));
        }
    }

    // REFERENCE Functions;
    public Waypoint InputWPByName(string n)
    {
        foreach (Waypoint wp in inputWPs)
        {
            if (wp.name == n)
                return wp;
        }

        return null;
    }
}