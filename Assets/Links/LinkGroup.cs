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
    public List<Waypoint> routeSeq = new List<Waypoint>();
    public List<Link> links = new List<Link>();

    // Calibration vars;
    float speedFactor = 50f;

    // GET Functions;
    public ReadOnlyCollection<Waypoint> RouteSeq {
        get { return routeSeq.AsReadOnly(); }
    }

    public ReadOnlyCollection<Link> Links {
        get { return links.AsReadOnly(); }
    }

    // ACTION Functions;
    public override IEnumerator GraphicalSolve(int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        foreach (var link in Links)
            yield return link.StartCoroutine(link.SendAB(true, (int)(link.GetLength() * Settings.countDown / speedFactor), values[0]));
    }

    public override IEnumerator GraphicalReturn(int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        for (int i = Links.Count - 1; i >= 0; --i)
            yield return Links[i].StartCoroutine(Links[i].SendAB(false, (int)(Links[i].GetLength() * Settings.countDown / speedFactor), values[0]));
    }

    public void Add(Waypoint wp) {
        routeSeq.Add(wp);
        if (routeSeq.Count > 1)
            links.Add(Items.NewStraightLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, transform));
    }

    public void AddAt(Waypoint wp, int ind) {
        routeSeq.Insert(ind,wp);
        if (routeSeq.Count > 1)
            links.Insert(ind,Items.NewStraightLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, transform));

    }

    public void Remove(Waypoint wp) {
        int ind = routeSeq.IndexOf(wp);
        routeSeq.Remove(wp);
        Destroy(links[ind-1].gameObject);
        links.RemoveAt(ind-1);

    }

    public void RemoveAt(int ind) {
        Destroy(links[ind - 1].gameObject);
        links.RemoveAt(ind - 1);
        routeSeq.RemoveAt(ind);
    }


    public void AddCirc(Waypoint wp, GameObject center) {
        routeSeq.Add(wp);
        if (routeSeq.Count == 1)
            throw new System.Exception();

        links.Add(Items.NewCircleLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, center, transform));
    }

    public void AddCircAt(Waypoint wp, GameObject center, int ind) {
        routeSeq.Insert(ind,wp);
        if (routeSeq.Count == 1)
            throw new System.Exception();

        links.Insert(ind,Items.NewCircleLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, center, transform));
    }

    public IEnumerator SetState(int state, int cd) {
        foreach (Link l in Links)
            l.StartCoroutine(l.SetState(state, cd));
        yield return null;
    }

    // UPDATE Functions;
    public IEnumerator UpdateLinks() {
        foreach (Link l in Links)
            l.StartCoroutine(l.UpdateLinks());
        yield return null;
    }


}