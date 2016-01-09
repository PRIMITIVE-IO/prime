using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using UnityEngine;
//note: needs to extend graphical controller but ignores game object
public class LinkGroup : GraphicalController {

    // Persistent objects;
    List<Waypoint> routeSeq = new List<Waypoint>();
    List<bool> forRev = new List<bool>();
    public List<Link> links = new List<Link>();
    List<LinkGroup> afterSplit = new List<LinkGroup>();

    CallFunct caller;
    IOFunct receiverIO;
    public IOFunct parentIO;
    public FunctCont parentFunctC;
    OBJ parentOBJ;
    Waypoint tipWP;

    Waypoint privCond;
    Waypoint pubCond;
    bool leftSide;
    bool recursive = false;

    // state variables
    bool enterLeft = false;
    public bool drawn = false;
    bool update = false;

    // Calibration vars;
    float speedFactor = 50f;

    // GET Functions;
    public ReadOnlyCollection<Link> Links
    {
        get { return links.AsReadOnly(); }
    }

    // ACTION Functions;
    public void LinkCallToIO(CallFunct passCaller, IOFunct passReceiverIO) {
        // Set up caller and receiverIO;
        caller = passCaller;
        receiverIO = passReceiverIO;

        caller.receiverIO = receiverIO;
        caller.mySendLinks.Add(this);
        parentIO = caller.GetIOFunct();
        parentFunctC = parentIO.parentFunctCont;

        // add 2 existing escape links from caller;
        AddLink(caller.escLink1, true, true);
        AddLink(caller.escLink2, true, true);
        caller.routingWPs[1].myReceiver = receiverIO;
        Waypoint lastWP = caller.routingWPs[1];

        if (parentFunctC.name != "SYSIO") {
            // not SysIO;
            // add linkG to Obj update list;
            parentOBJ = parentFunctC.parentObj;
            parentOBJ.extLinkGs.Add(this);

            // set up ordination;
            bool escUp = true; // goes out;
            if (!(parentOBJ != receiverIO.parentFunctCont.parentObj || parentFunctC.parentMem == receiverIO.parentFunctCont.parentMem) && parentFunctC.parentMem.pub)
                escUp = false; // drops from pub to priv;       

            if (parentIO == receiverIO)
                recursive = true;

            caller.routingWPs[1].escUp = escUp;

            if (!recursive) {
                // search existing escape WPs to determine if one already exists;                
                Waypoint result = parentFunctC.FindTipWP(receiverIO);

                if (result == null)
                    result = parentFunctC.NewTip(escUp, receiverIO); // create new tipWP;

                caller.routingWPs[1].selfInd = result.selfInd;
                if (escUp)
                    caller.routingWPs[1].extInd = result.extInd;
                else
                    caller.routingWPs[1].intInd = result.intInd;
                List<Waypoint> dest = result.parentList;
                parentFunctC.AddToEscRoute(caller.routingWPs[1], dest);
                tipWP = dest[0];
                // problem here..;                
                if (!escUp)
                    lastWP = parentIO.parentFunctCont.routingWPs[3];
                else
                    lastWP = parentIO.parentFunctCont.routingWPs[1];
            }
            else {
                parentFunctC.AddToEscRoute(caller.routingWPs[1], parentFunctC.recWPsR);
                tipWP = parentFunctC.routingWPs[5];
                lastWP = parentFunctC.routingWPs[5];
            }
            caller.routingWPs[1].myTip = tipWP;

            if (!parentFunctC.parentMem.pub && parentFunctC.parentMem != receiverIO.parentFunctCont.parentMem) {
                // private to public -> link through privPub conduits;
                parentFunctC.parentMem.privPubLinkGs.Add(this);
                Waypoint intMemLWP = parentFunctC.parentMem.intMemLWP;
                Waypoint intMemRWP = parentFunctC.parentMem.intMemRWP;
                if (Vector3.Distance(lastWP.transform.position, intMemLWP.transform.position) < Vector3.Distance(lastWP.transform.position, intMemRWP.transform.position)) {
                    privCond = intMemLWP;
                    pubCond = parentFunctC.parentObj.pubMem.intMemLWP;

                    parentFunctC.parentMem.AddCircLinks(lastWP, intMemLWP, this);
                    lastWP = intMemLWP;

                    AddLink(parentFunctC.parentMem.intMemLinkL, true, false);
                    lastWP = parentFunctC.parentMem.intMemLinkL.To;
                    leftSide = true;
                }
                else {
                    privCond = intMemRWP;
                    pubCond = parentFunctC.parentObj.pubMem.intMemRWP;

                    parentFunctC.parentMem.AddCircLinks(lastWP, intMemRWP, this);
                    lastWP = intMemRWP;

                    AddLink(parentFunctC.parentMem.intMemLinkR, true, false);
                    lastWP = parentFunctC.parentMem.intMemLinkR.To;
                    leftSide = false;
                }
            }

            if (escUp) {
                // Call links to IO in same mem or IO on other OBJ pub mem;   
                if (parentOBJ != receiverIO.parentFunctCont.parentObj) {
                    // External -> find corresponding intObjWP;                    
                    receiverIO.parentFunctCont.parentObj.extLinkGs.Add(this);
                    foreach (Waypoint intObWP in parentOBJ.pubMem.intObWPs)
                        if (intObWP.myObj == receiverIO.parentFunctCont.parentObj) {
                            caller.intObWP = intObWP;
                            break;
                        }

                    // Add curve to intObWP / then line to pair intObWP;
                    parentOBJ.pubMem.AddCircLinks(lastWP, caller.intObWP, this);
                    lastWP = caller.intObWP;

                    bool forward = true;
                    if (caller.intObWP.myIntObjLink.From != routeSeq[routeSeq.Count - 1])
                        forward = false;

                    AddLink(caller.intObWP.myIntObjLink, forward, false);
                    if (forward)
                        lastWP = caller.intObWP.myIntObjLink.To;
                    else
                        lastWP = caller.intObWP.myIntObjLink.From;
                }
            }
        }
        else {
            // SYSIO;
            // find SysIO cond to obj cond and add;
            int cw = 0;
            for (int i = 1; i < receiverIO.parentFunctCont.parentObj.pubMem.intObWPs.Count; ++i) {
                Waypoint intObWP = receiverIO.parentFunctCont.parentObj.pubMem.intObWPs[i];
                if (Vector3.Distance(intObWP.transform.position, caller.routingWPs[0].transform.position) < Vector3.Distance(receiverIO.parentFunctCont.parentObj.pubMem.intObWPs[cw].transform.position, caller.routingWPs[0].transform.position))
                    cw = i;
            }
            lastWP = receiverIO.parentFunctCont.parentObj.pubMem.intObWPs[cw];
            AddLink(lastWP.myIntObjLink, true, false);
        }
        
        if (!recursive) {
            // add final circle Links to end and route end;
            float d1 = Vector3.Distance(lastWP.transform.position, receiverIO.parentFunctCont.routingWPs[0].transform.position);
            float d2 = Vector3.Distance(lastWP.transform.position, receiverIO.parentFunctCont.routingWPs[1].transform.position);

            if (d1 < d2) {
                enterLeft = true;
                receiverIO.parentFunctCont.parentMem.AddCircLinks(lastWP, receiverIO.parentFunctCont.routingWPs[0], this);
                AddLink(receiverIO.entryLinksL[4], true, true);
                AddLink(receiverIO.entryLinksL[2], true, true);
                AddLink(receiverIO.entryLinksL[1], true, true);
                AddLink(receiverIO.entryLinksL[0], true, true);
            }
            else {
                receiverIO.parentFunctCont.parentMem.AddCircLinks(lastWP, receiverIO.parentFunctCont.routingWPs[1], this);
                AddLink(receiverIO.entryLinksR[4], true, true);
                AddLink(receiverIO.entryLinksR[2], true, true);
                AddLink(receiverIO.entryLinksR[1], true, true);
                AddLink(receiverIO.entryLinksR[0], true, true);
            }
        }
        else {
            // add recursive route end;
            AddLink(parentIO.entryLinksR[3], true, true);
            AddLink(receiverIO.entryLinksR[1], true, true);
            AddLink(receiverIO.entryLinksR[0], true, true);
        }
        
        

    }

    public void LinkCallToVal(CallFunct cf, HoldFunct vd) {
        Add(vd.returnWP);

        // go to nucleus;
        Membrane parentMem = cf.GetIOFunct().parentFunctCont.parentMem;
        Waypoint newEsc = Items.NewWaypoint(false, "escVar");
        newEsc.escUp = false;
        newEsc.toNuc = true;
        newEsc.transform.parent = parentMem.transform;
        parentMem.escWPs.Add(newEsc);
        newEsc.myEscPair = cf.returnWP;
        AddCirc(newEsc, parentMem.parentObj);
        links[links.Count - 1].GetComponent<CircleLink>().tailOut = true;

        Add(cf.returnWP);

    }

    public override IEnumerator GraphicalError() {
#warning seems unsafe
        var a = transform.parent.GetComponent<GraphicalController>();
        if (a)
            yield return StartCoroutine(a.GraphicalError());
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        int count = 0;
        foreach (var link in Links) {
            yield return link.StartCoroutine(link.SendAB(forRev[count], (int)(link.GetLength() * Settings.realCountDown / speedFactor), (values != null && values.Length > 0) ? values[0] : 0));
            count++;
        }

        for (int g = 0; g < afterSplit.Count - 1; ++g) {
            afterSplit[g].StartCoroutine(afterSplit[g].GraphicalSolve(1));
        }
        if (afterSplit.Count > 0)
            yield return afterSplit[afterSplit.Count - 1].StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalSolve(1));
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        for (int i = Links.Count - 1; i >= 0; --i)
            yield return Links[i].StartCoroutine(Links[i].SendAB(!forRev[i], (int)(Links[i].GetLength() * Settings.realCountDown / speedFactor), (values != null && values.Length > 0) ? values[0] : 0));

        for (int g = 0; g < afterSplit.Count - 1; ++g) {
            afterSplit[g].StartCoroutine(afterSplit[g].GraphicalReturn(1));
        }
        if (afterSplit.Count > 0)
            yield return afterSplit[afterSplit.Count - 1].StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalReturn(1));

    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }

    public void Add(Waypoint wp) {
        routeSeq.Add(wp);
        if (routeSeq.Count > 1) {
            links.Add(Items.NewStraightLink(routeSeq[routeSeq.Count - 2], wp, transform));
            forRev.Add(true);
        }
    }

    public void AddLink(Link link, bool forward, bool thin) {
        links.Add(link);
        forRev.Add(forward);
        if (forward)
            routeSeq.Add(link.To);
        else
            routeSeq.Add(link.From);
        link.AddToLinkG(this, thin);
    }

    public void InsertLink(Link link, int ind, bool forward, bool thin) {
        links.Insert(ind, link);
        forRev.Insert(ind, forward);
        if (forward)
            routeSeq.Insert(ind, link.To);
        else
            routeSeq.Insert(ind, link.From);
        link.AddToLinkG(this, thin);
    }

    public void Insert(Waypoint wp, int ind) {
        routeSeq.Insert(ind, wp);
        if (routeSeq.Count > 1) {
            links.Insert(ind - 1, Items.NewStraightLink(routeSeq[ind - 1], wp, transform));
            forRev.Add(true);
            if (ind < links.Count)
                links[ind].From = wp;
        }
    }

    public void AddCirc(Waypoint wp, OBJ center) {
        routeSeq.Add(wp);
        if (routeSeq.Count == 1)
            throw new System.Exception();

        forRev.Add(true);
        links.Add(Items.NewCircleLink(routeSeq[routeSeq.Count - 2], routeSeq[routeSeq.Count - 1], center, transform));
    }

    public void AddSubPath(string n, params Waypoint[] wps) {
        if (wps.Length < 2)
            throw new NotImplementedException();
        LinkGroup lg = Items.NewLinkGroup(n);
        lg.transform.SetParent(transform, false);

        foreach (Waypoint wp in wps)
            lg.Add(wp);

        afterSplit.Add(lg);
    }

    public IEnumerator SetState(int state, int cd) {
        foreach (Link l in Links)
            if (l.gameObject.activeInHierarchy)
                l.StartCoroutine(l.SetState(state, cd));

        foreach (LinkGroup g in afterSplit)
            g.StartCoroutine(g.UpdateLinks());

        yield return null;
    }

    public void Show(bool passShow) {
        shown = passShow;
        foreach (Link l in links) {
            l.gameObject.SetActive(shown);
        }
    }

    // UPDATE Functions;
    public IEnumerator UpdateLinks() {
        if (update)
            yield break;

        update = true;
        yield return null;
        foreach (Link l in Links)
            if (l.gameObject.activeInHierarchy)
                l.UpdateLink(false);

        update = false;
    }

    public void UpdateRouteEnd() {
        if (!drawn)
            return;

        // connect end of sequence with closest IO entry point;
        int mod = 0;
        if (!recursive)
            mod = 1;
        if (routeSeq.Count > 3 + mod) {
            Vector3 test = routeSeq[routeSeq.Count - 4 - mod].transform.position;
            float d1 = Vector3.Distance(test, receiverIO.routingWPs[2 + mod * 2].transform.position);
            float d2 = Vector3.Distance(test, receiverIO.routingWPs[3 + mod * 2].transform.position);

            if ((d1 < d2 && !enterLeft) || (d1 >= d2 && enterLeft)) {
                // swap end waypoints to link to other IO rouWP;
                enterLeft = !enterLeft;

                if (enterLeft) {
                    receiverIO.entryLinksR[0].RemoveLinkG(this);
                    receiverIO.entryLinksR[1].RemoveLinkG(this);
                    links[links.Count - 3 - mod].To = receiverIO.routingWPs[2 + mod * 2];
                    if (!recursive) {
                        receiverIO.entryLinksR[2].RemoveLinkG(this);
                        links[links.Count - 3] = receiverIO.entryLinksL[2];
                        receiverIO.entryLinksL[2].AddToLinkG(this, true);
                    }
                    links[links.Count - 2] = receiverIO.entryLinksL[1];
                    links[links.Count - 1] = receiverIO.entryLinksL[0];
                    receiverIO.entryLinksL[1].AddToLinkG(this, true);
                    receiverIO.entryLinksL[0].AddToLinkG(this, true);
                }
                else {
                    receiverIO.entryLinksL[0].RemoveLinkG(this);
                    receiverIO.entryLinksL[1].RemoveLinkG(this);
                    links[links.Count - 3 - mod].To = receiverIO.routingWPs[3 + mod * 2];
                    if (!recursive) {
                        receiverIO.entryLinksL[2].RemoveLinkG(this);
                        links[links.Count - 3] = receiverIO.entryLinksR[2];
                        receiverIO.entryLinksR[2].AddToLinkG(this, true);
                    }
                    links[links.Count - 2] = receiverIO.entryLinksR[1];
                    links[links.Count - 1] = receiverIO.entryLinksR[0];
                    receiverIO.entryLinksR[1].AddToLinkG(this, true);
                    receiverIO.entryLinksR[0].AddToLinkG(this, true);
                }
                routeSeq[routeSeq.Count - 3 - mod] = links[links.Count - 2 - mod].From;
                links[links.Count - 3 - mod].UpdateLink(false);
            }
        }
    }

    public void UpdatePrivPubCond() {
        if (Vector3.Distance(tipWP.transform.position, parentFunctC.parentMem.intMemLWP.transform.position) < Vector3.Distance(tipWP.transform.position, parentFunctC.parentMem.intMemRWP.transform.position)) {
            if (!leftSide) {
                privCond = CondLoop(privCond, true, true);
                pubCond = CondLoop(pubCond, true, false);
                leftSide = true;
                StartCoroutine(UpdateLinks());
            }
        }
        else {
            if (leftSide) {
                privCond = CondLoop(privCond, false, true);
                pubCond = CondLoop(pubCond, false, false);
                leftSide = false;
                StartCoroutine(UpdateLinks());
            }
        }
    }

    Waypoint CondLoop(Waypoint testWP, bool left, bool priv) {
        foreach (Waypoint wp in routeSeq) {
            if (wp == testWP) {
                if (left && priv)
                    testWP = parentFunctC.parentMem.intMemLWP;
                else if (!left && priv)
                    testWP = parentFunctC.parentMem.intMemRWP;
                else if (left && !priv)
                    testWP = parentFunctC.parentObj.pubMem.intMemLWP;
                else
                    testWP = parentFunctC.parentObj.pubMem.intMemRWP;
                int ind = routeSeq.IndexOf(wp);
                if (left && priv)
                    links[ind - 1] = parentFunctC.parentObj.privMem.intMemLinkL;
                else if (!left && priv)
                    links[ind - 1] = parentFunctC.parentObj.privMem.intMemLinkR;
                if (priv)
                    routeSeq[ind] = testWP;
                break;
            }
        }
        return testWP;
    }

}