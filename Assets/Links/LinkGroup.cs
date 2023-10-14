using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Function;
using Items;
using Object;
using UnityEngine;

//note: needs to extend graphical controller but ignores game object
namespace Links
{
    public class LinkGroup : GraphicalController
    {
        // Persistent objects;
        public List<Waypoint> routeSeq = new();
        public List<bool> forRev = new();
        public List<Link> links = new();
        List<LinkGroup> afterSplit = new();

        public CallGC caller;
        public IOGC receiverIO;
        public IOGC parentIO;
        public FunctionDeclGC parentFunctC;
        ObjectGC parentObjectGC;
        Waypoint tipWP;

        Waypoint privCond;
        Waypoint pubCond;
        bool leftSide;
        bool recursive;
        bool escUp = true;
        public Waypoint[] startWPs = new Waypoint[3];
        public Waypoint[] termWPs = new Waypoint[3];

        // state variables
        bool enterLeft;
        public bool drawn;
        bool update;
        public bool twoWay;

        // Calibration vars;
        float speedFactor = 100f * Settings.globalScale;

        // GET Functions;
        public ReadOnlyCollection<Link> Links => links.AsReadOnly();

        // ACTION Functions;
        public void LinkCallToIO(CallGC passCaller, IOGC passReceiverIO)
        {
            // Set up caller and receiverIO;
            caller = passCaller;
            receiverIO = passReceiverIO;

            // Set up external references;
            caller.receiverIO = receiverIO;
            caller.myEscLG = this;
            parentIO = caller.ioFunct;
            parentFunctC = parentIO.parentFDGC;
            caller.routingWPs[1].myReceiver = receiverIO;

            name = "LinkGroup:" + parentFunctC.name + "->" + receiverIO.parentFDGC.name;

            if (parentFunctC.name != "main")
            {
                // not SysIO;
                // add linkG to Obj update list;
                parentObjectGC = parentFunctC.parentObj;
                parentObjectGC.extLinkGs.Add(this);

                // set up ordination;
                if (!(parentObjectGC != receiverIO.parentFDGC.parentObj ||
                      parentFunctC.parentMem == receiverIO.parentFDGC.parentMem) && parentFunctC.parentMem.pub)
                    escUp = false; // drops from pub to priv;       

                if (parentIO == receiverIO)
                    recursive = true;

                caller.routingWPs[1].escUp = escUp;

                if (!recursive)
                {
                    // search existing escape WPs to determine if one already exists;                
                    Waypoint result = parentFunctC.FindTipWP(receiverIO, caller.right);

                    if (result == null)
                        result = parentFunctC.NewTip(escUp, receiverIO, caller.right); // create new tipWP;

                    caller.routingWPs[1].selfInd = result.selfInd;
                    if (escUp)
                        caller.routingWPs[1].extInd = result.extInd;
                    else
                        caller.routingWPs[1].intInd = result.intInd;
                    List<Waypoint> dest = result.parentList;
                    parentFunctC.AddToEscRoute(caller.routingWPs[1], this, dest);
                    tipWP = dest[0];
                }
                else
                {
                    parentFunctC.AddToEscRoute(caller.routingWPs[1], this, parentFunctC.recWPsR);
                    tipWP = parentFunctC.recWPsR[0];
                    //caller.routingWPs[1].myTip = 
                }

                caller.routingWPs[1].myTip = tipWP;

                if (!parentFunctC.parentMem.pub && parentFunctC.parentMem != receiverIO.parentFDGC.parentMem)
                    parentFunctC.parentMem.privPubLinkGs.Add(this);

                if (escUp)
                    if (parentObjectGC != receiverIO.parentFDGC.parentObj)
                        receiverIO.parentFDGC.parentObj.extLinkGs.Add(this);
            }
            else
                receiverIO.parentFDGC.parentObj.extLinkGs.Add(this);
        }

        public void LinkCallToVal(CallGC cf, ValDeclGC vd)
        {
            caller = cf;

            // RELINK
            //   Add(vd.returnWP);

            // go to nucleus;
            Membrane parentMem = cf.ioFunct.parentFDGC.parentMem;
            Waypoint newEsc = Items.Items.NewWaypoint(false, "escVar", false);
            newEsc.escUp = false;
            newEsc.toNuc = true;
            newEsc.transform.SetParent(parentMem.transform, false);
            parentMem.escWPs.Add(newEsc);
            newEsc.myEscPair = cf.returnWP;
            //   AddCirc(newEsc, parentMem.parentObj);
            //links[links.Count - 1].GetComponent<CircleLink>().tailOut = true;

            //   Add(cf.returnWP);
        }

        public void Establish()
        {
            // add 2 existing escape links from caller;
            if (caller == null)
                return;
            routeSeq.Add(caller.routingWPs[0]);
            AddLink(caller.escLink1, true, true);
            AddLink(caller.escLink2, true, true);
            Waypoint lastWP = caller.routingWPs[1];

            if (parentFunctC.name != "main")
            {
                if (!recursive)
                {
                    AddLink(tipWP.myEscLink, true, true);
                    lastWP = tipWP.myEscLink.To;
                }
                else
                {
                    tipWP = parentFunctC.routingWPs[5];
                    lastWP = parentFunctC.routingWPs[5];
                }

                if (!parentFunctC.parentMem.pub && parentFunctC.parentMem != receiverIO.parentFDGC.parentMem)
                {
                    // private to public -> link through privPub conduits;
                    Waypoint intMemLWP = parentFunctC.parentMem.intMemLWP;
                    Waypoint intMemRWP = parentFunctC.parentMem.intMemRWP;
                    startWPs[0] = lastWP;
                    if (Vector3.Distance(lastWP.transform.position, intMemLWP.transform.position) <
                        Vector3.Distance(lastWP.transform.position, intMemRWP.transform.position))
                    {
                        privCond = intMemLWP;
                        pubCond = parentFunctC.parentObj.pubMem.intMemLWP;

                        termWPs[0] = intMemLWP;
                        parentFunctC.parentMem.AddCircLinks(lastWP, intMemLWP, this);
                        lastWP = intMemLWP;

                        AddLink(parentFunctC.parentMem.intMemLinkL, true, false);
                        lastWP = parentFunctC.parentMem.intMemLinkL.To;
                        leftSide = true;
                    }
                    else
                    {
                        privCond = intMemRWP;
                        pubCond = parentFunctC.parentObj.pubMem.intMemRWP;

                        termWPs[0] = intMemRWP;
                        parentFunctC.parentMem.AddCircLinks(lastWP, intMemRWP, this);
                        lastWP = intMemRWP;

                        AddLink(parentFunctC.parentMem.intMemLinkR, true, false);
                        lastWP = parentFunctC.parentMem.intMemLinkR.To;
                        leftSide = false;
                    }
                }

                if (escUp)
                {
                    // Call links to IO in same mem or IO on other ObjectGC pub mem;   
                    if (parentObjectGC != receiverIO.parentFDGC.parentObj)
                    {
                        // External -> find corresponding intObjWP;                   
                        foreach (Waypoint intObWP in parentObjectGC.pubMem.intObWPs)
                            if (intObWP.myObj == receiverIO.parentFDGC.parentObj)
                            {
                                caller.intObWP = intObWP;
                                break;
                            }

                        // Add curve to intObWP / then line to pair intObWP;
                        startWPs[1] = lastWP;
                        termWPs[1] = caller.intObWP;
                        parentObjectGC.pubMem.AddCircLinks(lastWP, caller.intObWP, this);
                        lastWP = caller.intObWP;

                        // determine direction of intOpWP;
                        bool forward = true;
                        lastWP = caller.intObWP.myIntObjLink.To;
                        if (caller.intObWP.myIntObjLink.From != routeSeq[routeSeq.Count - 1])
                        {
                            forward = false;
                            lastWP = caller.intObWP.myIntObjLink.From;
                        }

                        AddLink(caller.intObWP.myIntObjLink, forward, false);
                    }
                }
            }
            else
            {
                // SYSIO;
                // find SysIO cond to obj cond and add;
                //       AddLink(receiverIO.parentFDGC.parentObj.parentObjGroup.centerLink, true, true);
                lastWP = receiverIO.parentFDGC.parentMem.intObWPs[0];
                AddLink(lastWP.myIntObjLink, false, false);
            }

            if (!recursive)
            {
                startWPs[2] = lastWP;

                // add final circle Links to end and route end;
                float d1 = Vector3.Distance(startWPs[2].transform.position,
                    receiverIO.parentFDGC.routingWPs[0].transform.position);
                float d2 = Vector3.Distance(startWPs[2].transform.position,
                    receiverIO.parentFDGC.routingWPs[1].transform.position);

                if (d1 < d2)
                {
                    enterLeft = true;
                    termWPs[2] = receiverIO.parentFDGC.routingWPs[0];
                    receiverIO.parentFDGC.parentMem.AddCircLinks(startWPs[2], termWPs[2], this);
                    AddLink(receiverIO.entryLinksL[4], true, true);
                    AddLink(receiverIO.entryLinksL[2], true, true);
                    AddLink(receiverIO.entryLinksL[1], true, true);
                    AddLink(receiverIO.entryLinksL[0], true, true);
                }
                else
                {
                    termWPs[2] = receiverIO.parentFDGC.routingWPs[1];
                    receiverIO.parentFDGC.parentMem.AddCircLinks(startWPs[2], termWPs[2], this);
                    AddLink(receiverIO.entryLinksR[4], true, true);
                    AddLink(receiverIO.entryLinksR[2], true, true);
                    AddLink(receiverIO.entryLinksR[1], true, true);
                    AddLink(receiverIO.entryLinksR[0], true, true);
                }
            }
            else
            {
                // add recursive route end;
                AddLink(parentIO.entryLinksR[3], true, true);
                AddLink(receiverIO.entryLinksR[1], true, true);
                AddLink(receiverIO.entryLinksR[0], true, true);
            }
        }

        public void Clear()
        {
            int tot = links.Count;
            for (int ii = 0; ii < tot; ii++)
                RemoveLink(links[0]);

            routeSeq.Clear();
        }

        public IEnumerator SetState(int state, int cd)
        {
            foreach (Link l in Links)
                if (l.gameObject.activeInHierarchy)
                    l.StartCoroutine(l.SetState(l.Clones[0], state, cd));

            foreach (LinkGroup g in afterSplit)
                g.StartCoroutine(g.UpdateLinks());

            yield return null;
        }

        public void Show(bool passShow)
        {
            built = passShow;
            foreach (Link l in links)
            {
                if (l.transform.parent.tag == "OBJECT")
                {
                    if (!built || l.transform.parent.GetComponent<ObjectGC>().exp)
                        l.Show(passShow, false); // show/hide if parent is Object and exp or !shown;
                }
                else
                    l.Show(passShow, false);
            }
        }

        void ZeroOut()
        {
            // reset all links to 0;
            foreach (Link link in links)
            {
                if (link.straightLink)
                {
                    link.Clones[0].transform.localScale = new Vector3(link.LW * .5f, link.LW * .5f, 0f);
                    link.Clones[0].transform.position = link.From.transform.position;
                }
                else
                    link.Clones[0].GetComponent<Polygon>()
                        .DrawLine(new[] { Vector3.zero, Vector3.zero }, link.LW, false, 2);
            }
        }

        public IEnumerator Blink()
        {
            // Draw each link in sequence for "blink" animation;
            ZeroOut();

            // animate;
            for (int ii = 0; ii < Links.Count; ii++)
            {
                Links[ii].UpdateLink(true);
                if (Links[ii].gameObject.activeInHierarchy)
                    yield return Links[ii].StartCoroutine(Links[ii].Blink(Links[ii].GetComponent<Polygon>(), forRev[ii],
                        Convert.ToInt16(Links[ii].GetLength() * 10 / speedFactor), false, null));
            }
        }

        // GRAPHICAL Functions;
        public override IEnumerator GraphicalError()
        {
#warning seems unsafe
            GraphicalController a = transform.parent.GetComponent<GraphicalController>();
            if (a)
                yield return StartCoroutine(a.GraphicalError());
        }

        public override IEnumerator GraphicalSolve(params int[] values)
        {
            Establish();
            UpdateLinks();
            ZeroOut();

            // clone links for send / if two-way -> clone 2nd set for the return route;
            Polygon cloneLink;
            Polygon twoWayPair;
            List<Polygon> cloneLinks = new List<Polygon>();
            foreach (Link link in Links)
            {
                cloneLink = link.SmartClone(null, 1);
                link.PerformUpdateLink(cloneLink);
                link.StartCoroutine(link.SetState(cloneLink, 2, 0));
                cloneLinks.Add(cloneLink);
                if (twoWay)
                {
                    // create return path;
                    twoWayPair = link.SmartClone(this, 0);
                    cloneLink.twoWayPair = twoWayPair;
                    link.StartCoroutine(link.SetState(twoWayPair, 3, 0));

                    // zero out;
                    if (link.straightLink)
                    {
                        twoWayPair.transform.localScale = new Vector3(twoWayPair.transform.localScale.x,
                            twoWayPair.transform.localScale.y, 0f);
                        twoWayPair.transform.position = link.From.transform.position;
                    }
                    else
                        twoWayPair.GetComponent<Polygon>()
                            .DrawLine(new[] { Vector3.zero, Vector3.zero }, link.LW, false, 2);
                }
            }

            // send vars along each link / if two-way -> include trailing link;
            for (int ii = 0; ii < Links.Count; ii++)
                if (Links[ii].gameObject.activeInHierarchy)
                    yield return Links[ii].StartCoroutine(Links[ii].SendAB(cloneLinks[ii], forRev[ii],
                        Convert.ToInt16(Links[ii].GetLength() * Settings.realCountDown / speedFactor),
                        (values != null && values.Length > 0) ? values[0] : 0));


            // Continue the link animation to split LinkGroups;
            for (int g = 0; g < afterSplit.Count - 1; ++g)
                afterSplit[g].StartCoroutine(afterSplit[g].GraphicalSolve(values));

            if (afterSplit.Count > 0)
                yield return afterSplit[afterSplit.Count - 1]
                    .StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalSolve(values));
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            Polygon cloneLink;
            List<Polygon> cloneLinks = new List<Polygon>();
            foreach (Link link in Links)
            {
                if (!twoWay)
                    cloneLink = link.SmartClone(null, 1);
                else
                    cloneLink = link.FindInstance(this);
                cloneLinks.Add(cloneLink);
                link.StartCoroutine(link.SetState(cloneLink, 2, 0));
            }

            for (int i = Links.Count - 1; i >= 0; --i)
                yield return Links[i].StartCoroutine(Links[i].SendAB(cloneLinks[i], !forRev[i],
                    Convert.ToInt16(Links[i].GetLength() * Settings.realCountDown / speedFactor),
                    (values != null && values.Length > 0) ? values[0] : 0));

            for (int g = 0; g < afterSplit.Count - 1; ++g)
                afterSplit[g].StartCoroutine(afterSplit[g].GraphicalReturn(1));

            if (afterSplit.Count > 0)
                yield return afterSplit[afterSplit.Count - 1]
                    .StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalReturn(1));
        }

        // ADD / REMOVE Functions;
        public void AddLink(Link link, bool forward, bool thin)
        {
            if (!links.Contains(link))
            {
                links.Add(link);
                forRev.Add(forward);
                if (forward)
                    routeSeq.Add(link.To);
                else
                    routeSeq.Add(link.From);
                link.AddToLinkG(this, thin);
            }
        }

        public void RemoveLink(Link link)
        {
            int ind = links.IndexOf(link);
            link.RemoveFromLinkG(this);
            routeSeq.RemoveAt(ind + 1);
            forRev.RemoveAt(ind);
            links.Remove(link);
        }

        public void RemoveLink(Link link, Waypoint removeWP)
        {
            int ind = links.IndexOf(link);
            link.RemoveFromLinkG(this);
            routeSeq.Remove(removeWP);
            forRev.RemoveAt(ind);
            links.Remove(link);
        }

        public void InsertLink(Link link, int ind, bool forward, bool thin)
        {
            if (!links.Contains(link))
            {
                if (ind > links.Count)
                    ind = links.Count;
                links.Insert(ind, link);
                forRev.Insert(ind, forward);
                if (forward)
                    routeSeq.Insert(ind + 1, link.To);
                else
                    routeSeq.Insert(ind + 1, link.From);
                link.AddToLinkG(this, thin);
            }
        }

        public void InsertLink(Link link, int ind, bool forward, bool thin, Waypoint routeAdd, int ind2)
        {
            if (!links.Contains(link))
            {
                links.Insert(ind, link);
                forRev.Insert(ind, forward);
                routeSeq.Insert(ind2, routeAdd);
                link.AddToLinkG(this, thin);
            }
        }

        public void AddSubPath(string n, params Waypoint[] wps)
        {
            if (wps.Length < 2)
                throw new NotImplementedException();
            LinkGroup lg = Items.Items.NewLinkGroup(n);
            lg.transform.SetParent(transform, false);

            // RELINK
            //   foreach (Waypoint wp in wps)
            //      lg.Add(wp);

            afterSplit.Add(lg);
        }

        // UPDATE Functions;
        public IEnumerator UpdateLinks()
        {
            if (update)
                yield break;

            update = true;
            yield return null;
            foreach (Link l in Links)
                if (l.gameObject.activeInHierarchy)
                    l.UpdateLink(false);

            update = false;
        }

        public void UpdateRoute()
        {
            // Clear;
            foreach (Link link in links)
                link.RemoveFromLinkG(this);

            caller.escLink1.myLGs.Remove(this);
            caller.escLink2.myLGs.Remove(this);

            links.Clear();
            routeSeq.Clear();
            forRev.Clear();

            // Relink;
            LinkCallToIO(caller, receiverIO);
        }

        public void UpdateRouteEnd()
        {
            if (!drawn)
                return;

            // connect end of sequence with closest IO entry point;
            if (!recursive && startWPs[2] != null)
            {
                float d1 = Vector3.Distance(startWPs[2].transform.position,
                    receiverIO.parentFDGC.routingWPs[0].transform.position);
                float d2 = Vector3.Distance(startWPs[2].transform.position,
                    receiverIO.parentFDGC.routingWPs[1].transform.position);

                if ((d1 < d2 && !enterLeft) || (d1 >= d2 && enterLeft))
                {
                    // swap end waypoints to link to other IO rouWP;
                    enterLeft = !enterLeft;

                    if (enterLeft)
                    {
                        // reassign termWP and memLink.To;
                        termWPs[2] = receiverIO.parentFDGC.routingWPs[0];


                        // remove LG from RHS links;
                        receiverIO.entryLinksR[0].RemoveFromLinkG(this);
                        receiverIO.entryLinksR[1].RemoveFromLinkG(this);
                        receiverIO.entryLinksR[2].RemoveFromLinkG(this);
                        receiverIO.entryLinksR[4].RemoveFromLinkG(this);

                        // reassign to LHS links;
                        links[links.Count - 4] = receiverIO.entryLinksL[4];
                        routeSeq[routeSeq.Count - 5] = receiverIO.entryLinksL[4].From;
                        receiverIO.entryLinksL[4].AddToLinkG(this, true);

                        links[links.Count - 3] = receiverIO.entryLinksL[2];
                        routeSeq[routeSeq.Count - 4] = receiverIO.entryLinksL[2].From;
                        receiverIO.entryLinksL[2].AddToLinkG(this, true);

                        links[links.Count - 2] = receiverIO.entryLinksL[1];
                        routeSeq[routeSeq.Count - 3] = receiverIO.entryLinksL[1].From;
                        receiverIO.entryLinksL[1].AddToLinkG(this, true);

                        links[links.Count - 1] = receiverIO.entryLinksL[0];
                        routeSeq[routeSeq.Count - 2] = receiverIO.entryLinksL[0].From;
                        receiverIO.entryLinksL[0].AddToLinkG(this, true);
                    }
                    else
                    {
                        // reassign termWP and memLink.To;
                        termWPs[2] = receiverIO.parentFDGC.routingWPs[1];


                        // remove LG from LHS links;
                        receiverIO.entryLinksL[0].RemoveFromLinkG(this);
                        receiverIO.entryLinksL[1].RemoveFromLinkG(this);
                        receiverIO.entryLinksL[2].RemoveFromLinkG(this);
                        receiverIO.entryLinksL[4].RemoveFromLinkG(this);

                        // reassign to RHS links;
                        links[links.Count - 4] = receiverIO.entryLinksR[4];
                        routeSeq[routeSeq.Count - 5] = receiverIO.entryLinksR[4].From;
                        receiverIO.entryLinksR[4].AddToLinkG(this, true);

                        links[links.Count - 3] = receiverIO.entryLinksR[2];
                        routeSeq[routeSeq.Count - 4] = receiverIO.entryLinksR[2].From;
                        receiverIO.entryLinksR[2].AddToLinkG(this, true);

                        links[links.Count - 2] = receiverIO.entryLinksR[1];
                        routeSeq[routeSeq.Count - 3] = receiverIO.entryLinksR[1].From;
                        receiverIO.entryLinksR[1].AddToLinkG(this, true);

                        links[links.Count - 1] = receiverIO.entryLinksR[0];
                        routeSeq[routeSeq.Count - 2] = receiverIO.entryLinksR[0].From;
                        receiverIO.entryLinksR[0].AddToLinkG(this, true);
                    }
                }
            }
        }

        public void UpdatePrivPubCond()
        {
            // identify closest priv->pub conduit and relink if necessary;
            if (Vector3.Distance(tipWP.transform.position, parentFunctC.parentMem.intMemLWP.transform.position) <
                Vector3.Distance(tipWP.transform.position, parentFunctC.parentMem.intMemRWP.transform.position))
            {
                if (!leftSide)
                {
                    privCond = CondLoop(privCond, true, true);
                    termWPs[0] = privCond;
                    pubCond = CondLoop(pubCond, true, false);
                    leftSide = true;
                    StartCoroutine(UpdateLinks());
                }
            }
            else
            {
                if (leftSide)
                {
                    privCond = CondLoop(privCond, false, true);
                    termWPs[0] = privCond;
                    pubCond = CondLoop(pubCond, false, false);
                    leftSide = false;
                    StartCoroutine(UpdateLinks());
                }
            }
        }

        Waypoint CondLoop(Waypoint testWP, bool left, bool priv)
        {
            int ind1 = routeSeq.IndexOf(testWP);

            // reset the WP depending on new input params;
            Waypoint retWP;
            if (left && priv)
                retWP = parentFunctC.parentMem.intMemLWP;
            else if (!left && priv)
                retWP = parentFunctC.parentMem.intMemRWP;
            else if (left && !priv)
                retWP = parentFunctC.parentObj.pubMem.intMemLWP;
            else
                retWP = parentFunctC.parentObj.pubMem.intMemRWP;

            // reasign the priv->pub link conduit depending on new params;
            if (priv && ind1 < links.Count && ind1 >= 0)
            {
                if (left)
                    links[ind1] = parentFunctC.parentObj.privMem.intMemLinkL;
                else
                    links[ind1] = parentFunctC.parentObj.privMem.intMemLinkR;
            }

            if (ind1 >= 0 && ind1 < routeSeq.Count)
                routeSeq[ind1] = retWP;

            return retWP;
        }
    }
}