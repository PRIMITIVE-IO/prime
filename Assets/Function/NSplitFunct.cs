using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class NSplitFunct : Function {

    List<Link> returnLinks = new List<Link>();
    List<Vector> cloneVecs = new List<Vector>();

    // INIT Functions;
    void Awake() {
        totalInp = 1;
        Waypoint retWay = Items.NewWaypoint(true, "VAR");
        AddWaypoint(retWay, Vector3.zero, "I");
        returnWP = retWay;
    }

    public override void DrawBase() {

    }

    public override void DrawMachinery() {

    }

    // ACTION Functions;
    void NewBranch(Function ret, Waypoint wp) {
        Link newRet = Items.NewLink(baseF);
        newRet.LinkAB(returnWP, wp);
        returnLinks.Add(newRet);

    }

    public override void Return() {
        returnLink.SendAB(inputWPs[0].passenger, Settings.countDown);

        int counter = 0;
        foreach (Vector vec in cloneVecs) {
            returnLinks[counter].SendAB(vec, Settings.countDown);
            counter++;
        }

    }

    public override void Solve() {
        Vector passenger = inputWPs[0].passenger;
        Vector cloneVec;
        foreach (Link retLink in returnLinks) {
            cloneVec = passenger.Clone();
            cloneVecs.Add(cloneVec);
        }
    }

}
