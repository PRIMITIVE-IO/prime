using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

/* NUCLEUS: Contains data for Object
 * 
*/

public class Nucleus : Function {
    // Persistent Objects;
    public List<HoldFunct> NucList = new List<HoldFunct>(); // list of Holding functions in nucleus;
    public List<Polygon> sectionList = new List<Polygon>();
    List<List<Vector>> groupList = new List<List<Vector>>();

    GameObject ring;
    public Polygon filler;
    public OBJ parentObj;

    // State Vars;
    public float nucR = 3f * Settings.globalScale;

    // INIT Functions;
    protected new void Awake() {
        SetMain = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();

        // Add return WP at zero;
        AddWaypoint(Items.NewWaypoint(false, "U"), Vector3.zero, "U");

        // init ring and filler;
        ring = new GameObject();
        ring.transform.parent = transform;
        ring.name = "Ring";
        filler = Items.NewPoly(false);
        filler.transform.parent = ring.transform;
        filler.rend.material.color = Settings.memColor;

        // create new group section (won't always be like this);
        List<Vector> newList = NewVarGroup();
        groupList.Add(newList);

    }

    void Start() {
        // Update ring;
        UpdateR(0);
    }

    // ACTION Functions;
    public override IEnumerator GraphicalReturn(params int[] values) {
        throw new NotImplementedException();
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        throw new NotImplementedException();
    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }

    public void AddData(ValDeclSemanticController data) {
        // create hold for data to live in;
        HoldFunct newHold = data.gameObject.AddComponent<HoldFunct>();
        newHold.baseF = baseF;
        newHold.pub = false;
        newHold.StartCoroutine(newHold.SetState(1, 0));
        data.gameObject.tag = "FUNCT";
        data.gameObject.name = "HOLD";
        newHold.returnWP.SetName(data.ID);
        newHold.returnWP.Show(true, false, true);
        AttachHoldNuc(newHold);
        newHold.leg = Items.NewPoly(false);
        newHold.leg.transform.parent = newHold.transform;
        newHold.leg.rend.material.color = Settings.memColor;

        // create dataVec and insert;
        DataVec dv = Items.NewData(new GameObject(), data.value);
        newHold.returnWP.Hold(0);
        dv.transform.parent = newHold.returnWP.transform;
        SetDataHold(dv, newHold.inputWPs[0]);
        groupList[0].Add(dv);

        // update;
        UpdateR(0);
    }

    void AttachHoldNuc(HoldFunct passHold) {
        NucList.Add(passHold);
        passHold.transform.parent = transform;
    }

    void SetDataHold(DataVec dataContScript, Waypoint holdWay) {
        varList.Add(dataContScript);
        dataContScript.transform.position = holdWay.transform.position;
        holdWay.OrientName(1);
        holdWay.StartCoroutine(holdWay.SetState(1, 0));
    }

    public List<Vector> NewVarGroup() {
        // create wedge that groups vars / also create empty list;
        Polygon newGroup = Items.NewPoly(false);
        newGroup.transform.parent = ring.transform;
        newGroup.transform.localPosition = Vector3.zero;
        newGroup.rend.material.color = Settings.memColor;
        sectionList.Add(newGroup);
        return new List<Vector>();
    }

    // ANIMATION Functions;
    void UpdateR(int passCD) {
        nucR = ((float)varList.Count * .5f * Settings.globalScale) / 2f * Mathf.PI + 3f * Settings.globalScale;

        if (varList.Count == 0) { // plain ring;
            filler.DrawRing(nucR + .5f * Settings.globalScale, nucR, 1f);
            Vector3 currLabPos = parentObj.label.transform.localPosition;
            parentObj.label.transform.localPosition = new Vector3(currLabPos.x, currLabPos.y, -nucR - 4f * Settings.globalScale);
        }
        else
            StartCoroutine(Fan(passCD));
    }

    public override IEnumerator SetState(int passState, int passCD) {
        state = passState;
        filler.rend.material.color = outlineColorList[state];
        foreach (Polygon sec in sectionList)
            sec.rend.material.color = outlineColorList[state];

        yield break;
    }

    IEnumerator Fan(int passCD) {
        for (int ii = passCD; ii > 1; ii--) {
            Fanner(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        Fanner(1f);
    }

    void Fanner(float lerp) {
        // full ring divided into group sections;
        float ringTh = 1f * Settings.globalScale;

        // Filler "fills in" empty space up to 8 vars;
        float fillerAlph = 0f;
        filler.gameObject.SetActive(false);
        if (varList.Count < 8) {
            fillerAlph = (float)(8 - varList.Count) * 360f / 8f;
            filler.gameObject.SetActive(true);
            filler.curPrct = Mathf.Lerp(filler.curPrct, fillerAlph / 360f, lerp);
            filler.curR = Mathf.Lerp(filler.curR, nucR, lerp);
            filler.DrawRing(filler.curR + ringTh * .5f, filler.curR, filler.curPrct);
        }

        float biAlpha = (360f - fillerAlph) * .5f;
        float gap = .03f;
        float incAlph = (360f - fillerAlph) / (float)varList.Count;
        float edgePad = incAlph * .5f - 5f * Settings.globalScale;
        transform.localEulerAngles = new Vector3(0f, -biAlpha + edgePad + gap * 360f * .5f, 0f);

        // redraw group wedges;

        float prct;
        int count = 0;
        int prevVars = 0;
        int varCount;
        foreach (Polygon sec in sectionList) {
            varCount = groupList[count].Count;
            prct = (float)varCount / (float)varList.Count * (1f - fillerAlph / 360f) - gap;
            sec.curPrct = Mathf.Lerp(sec.curPrct, prct, lerp);
            sec.curR = Mathf.Lerp(sec.curR, nucR, lerp);
            sec.DrawRing(sec.curR + ringTh, sec.curR, sec.curPrct);
            sec.transform.localEulerAngles = new Vector3(0f, prevVars * incAlph - edgePad, 0f);
            prevVars += varCount;
            count++;
        }
        filler.transform.localEulerAngles = new Vector3(0f, prevVars * incAlph - edgePad - gap * 360f * .5f, 0f);

        // fan hold functs;
        count = 0;
        foreach (HoldFunct tempHold in NucList) {
            tempHold.transform.localEulerAngles = new Vector3(0f, count * incAlph, 0f);

            // private is at r4 / public is at r7;
            float ext = 4f * Settings.globalScale;
            if (tempHold.pub)
                ext = 7f * Settings.globalScale;

            tempHold.leg.DrawLine(new Vector3[2] { Vector3.zero, new Vector3(0f, 0f, ext) }, .5f * Settings.globalScale, false);
            tempHold.leg.transform.localPosition = new Vector3(0f, 0f, nucR);
            tempHold.inputWPs[0].transform.localPosition = new Vector3(0f, 0f, nucR + ext);

            count++;
        }

        Vector3 currLabPos = parentObj.label.transform.localPosition;
        parentObj.label.transform.localPosition = Vector3.Lerp(currLabPos, new Vector3(currLabPos.x, currLabPos.y, -nucR - 4f * Settings.globalScale), lerp);

    }

}
