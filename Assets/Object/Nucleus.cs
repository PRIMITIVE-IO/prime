using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

/* NUCLEUS: Contains data for Object
 * 
*/

public class Nucleus : Function
{
    // Persistent Objects;
    public List<DataVec> VarList = new List<DataVec>(); // list of vars held by nucleus;
    public List<Function> NucList = new List<Function>(); // list of Holding functions in nucleus;
    public Polygon back;
    public Polygon outline;

    // State Vars;
    int fanState; // 1 - collapse / 2 - equal spacing;
    public float nucR;

    // INIT Functions;
    void Awake()
    {
        back = Items.NewPoly(false);
        outline = Items.NewPoly(false);
        AddWaypoint(Items.NewWaypoint(false, null), new Vector3(0f, 0f, 0f), "U");
        UpdateR();
        RedrawCirc();
        back.rend.material.color = backColorList[1];
        outline.rend.material.color = backColorList[1];
    }

    public override void DrawMachinery()
    {

    }

    // ACTION Functions;
    public override IEnumerator GraphicalReturn(SemanticController sem)
    {
        throw new NotImplementedException();
    }

    public override IEnumerator GraphicalSolve(SemanticController sem)
    {
        throw new NotImplementedException();
    }

    public void AddData(string passName, int passData)
    {
        HoldFunct tempHold = (HoldFunct)Items.NewFunct("HOLD", true, 0);
        tempHold.inputWPs[0].SetName(passName);
        AttachHoldNuc(tempHold);
        SetDataHold(Items.NewData(passData), tempHold.inputWPs[0]);
    }

    void AttachHoldNuc(HoldFunct passHold)
    {
        NucList.Add(passHold);
        passHold.transform.parent = transform;
        Waypoint holdWay = (Waypoint)passHold.inputWPs[0];

        LinkContainer link = Items.NewLinkContainer(baseF);
        link.Blocked = true;
        passHold.returnLinks.Add(link);
        link.LinkAB(returnWP, holdWay);
        link.StartCoroutine(link.SetState(0, 0));
    }

    void SetDataHold(DataVec dataContScript, Waypoint holdWay)
    {
        VarList.Add(dataContScript);
        dataContScript.transform.position = holdWay.transform.position;
        holdWay.ReceiveVec(dataContScript, 0);
        holdWay.AddName();
        holdWay.OrientName(1);
        holdWay.StartCoroutine(holdWay.SetState(1, 0));
        UpdateR();
        RedrawCirc();
        StartCoroutine(Fan(2, 0));
    }

    // ANIMATION Functions;
    void UpdateR()
    {
        nucR = (float)(VarList.Count * .5f) / 2f * Mathf.PI + 3f;
    }

    void RedrawCirc()
    {
        back.DrawCirc(nucR, 1f);
        back.transform.parent = transform;

        outline.DrawRing(nucR + .5f, nucR, 1f);
        outline.transform.parent = transform;
    }

    public override IEnumerator SetState(int passState, int passCD)
    {
        state = passState;

        outline.rend.material.color = outlineColorList[state];
        back.rend.material.color = backColorList[state];

        yield break;
    }

    IEnumerator Fan(int passState, int passCD)
    {
        fanState = passState;
        Transform tempHold;
        int count = 0;
        int length = NucList.Count;
        foreach (HoldFunct tempHoldScript in NucList)
        {
            tempHold = tempHoldScript.transform;
            if (fanState == 2)
            {
                // equal spacing;
                tempHold.localEulerAngles = new Vector3(0f, 360f * ((float)count / (float)length), 0f);
            }
            else if (fanState == 1)
            {
                // 30 deg spacing;
                tempHold.localEulerAngles = new Vector3(0f, count * 30f, 0f);
            }
            tempHoldScript.inputWPs[0].transform.localPosition = new Vector3(0f, 0f, nucR);
            tempHoldScript.returnLinks[0].StartCoroutine(tempHoldScript.returnLinks[0].UpdateLink());
            count++;
        }
        yield break;
    }
}
