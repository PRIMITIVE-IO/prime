using UnityEngine;
using System.Collections;

public class MultFunct : Function
{

    Polygon mult;
    Ring ring;

    // Multiplying Vars;    
    DataVec data1;
    DataVec data2;
    Trit checkTrit;
    int checkLevel;

    float sep = 3f;

    // INIT Functions;
    public override IEnumerator GraphicalSolve(SemanticController source)
    {
        yield return null;
    }
    public override IEnumerator GraphicalReturn(SemanticController source)
    {
        yield return null;
    }

    void Awake()
    {
        backType = 2;
        Waypoint retWay = Items.NewWaypoint(true, "U");
        AddWaypoint(retWay, Vector3.zero, "I"); // point for return Var;
        returnWP = retWay;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, -Settings.varD1), "I"); // point for adding Var;
    }

    public override void DrawMachinery()
    {
        mult = Items.NewPoly(false);
        mult.DrawCirc(1f, 1f);
        mult.transform.parent = transform;
        mult.transform.localPosition = new Vector3(0f, 0f, -Settings.varD1 * .5f);
        OpList.Add(mult.rend);

        ring = Items.NewRing();
        ring.transform.parent = transform;
        ring.transform.localPosition = new Vector3(0f, 0f, -Settings.varD1);
        machineModels.Add(ring.rend);
        ring.transform.Translate(Vector3.up * .5f);

        base.DrawMachinery();
    }

    // Action Functions;
    public override void Solve()
    {
        // start checking var 2;
        data1 = (DataVec)varList[0];
        data2 = (DataVec)varList[1];

        OpList[0].material.color = outlineColorList[2];
        ring.dat = data2;

        checkLevel = 0;
        checkTrit = data2.tritArr[checkLevel];

        Checker(System.Convert.ToInt32((float)(Settings.countDown) * .5f));
    }

    // Animation Functions;
    void Checker(int passCD)
    {
        if (checkLevel == data2.tritArr.Count - 1)
        {
            // last bit in Checking process -> V2 is base 2 -> merge;
            StartCoroutine(Merge(Settings.countDown));
            return;
        }

        //CHECK;
        if (ring.Check(checkTrit) == 1)
        {
            // SPLIT Mult function into the sum of two Mult functions;
            multStack = true;

            // creat Add and also attach to returnToWP;
            AddFunct newAdd = (AddFunct)Items.NewFunct("ADD", false, 0);
            newAdd.Hold = false;
            newAdd.multStack = true;
            newAdd.AttachTo(returnToWP);

            if (checkLevel > 0)
            {
                // if not base add-> move up and link back down; 
                newAdd.transform.Translate(Vector3.up * sep);
                Link newLink = Items.NewLink(baseF);
                newLink.LinkAB(newAdd.returnWP, returnToWP);
                //newLink.StartCoroutine(newLink.UpdateLink());
                newAdd.returnLink = newLink;
            }

            // re-attach this mult to newAdd;
            AttachTo(newAdd.inputWPs[0]);
            localHomePos = new Vector3(0f, sep, 0f);
            if (!returnLink)
            {
                returnLink = Items.NewLink(baseF);
            }
            returnLink.LinkAB(returnWP, returnToWP);
            returnLink.StartCoroutine(returnLink.UpdateLink());

            // create second Mult;
            MultFunct newMult = (MultFunct)Items.NewFunct("MULT", false, 0);
            newMult.Hold = false;
            newMult.multStack = true;
            newMult.AttachTo(newAdd.inputWPs[1]);
            newMult.transform.position = transform.position;
            newMult.localHomePos = new Vector3(0f, sep, -Settings.varD1 * 1.7f);
            Link newLink2 = Items.NewLink(false);
            newMult.returnLink = newLink2;
            newLink2.LinkAB(newMult.returnWP, newMult.returnToWP);
            newLink2.StartCoroutine(newLink2.UpdateLink());

            // clone v1 and put in new Mult;         
            DataVec cloneV1 = (DataVec)data1.Clone();
            cloneV1.Toggle(true, 0);
            newMult.inputWPs[0].ReceiveVec(cloneV1, 0);

            // split v2 and put in new Mult;
            int splitVal = 1;
            for (int ii = 0; ii < checkLevel; ii++)
            {
                splitVal *= 2;
            }

            DataVec split2 = Items.NewData(splitVal);
            split2.Toggle(true, 0);
            newMult.inputWPs[1].ReceiveVec(split2, 0);

            checkTrit.StartCoroutine(checkTrit.Set(0, 0));
            checkTrit.SetData();
            data2.UpdateLabel();

            StartCoroutine(Spread(Settings.countDown, newMult));
        }

        // raise level of Ring;
        StartCoroutine(Rise(passCD));
    }

    IEnumerator Spread(int passCD, MultFunct newMult)
    {
        // animate;
        for (int ii = passCD; ii > 0; ii--)
        {
            MoveToLocal(Vector3.Lerp(transform.localPosition, localHomePos, (float)(passCD - ii) / passCD));
            newMult.MoveToLocal(Vector3.Lerp(newMult.transform.localPosition, newMult.localHomePos, (float)(passCD - ii) / passCD));
            yield return new WaitForFixedUpdate();
        }

        // On complete -> merge newMult;
        if (newMult.data2.tritArr.Count > 0)
        {
            newMult.checkTrit = newMult.data2.tritArr[newMult.data2.tritArr.Count - 1];
        }
        newMult.Merge(Settings.countDown);

    }

    IEnumerator Merge(int passCD)
    {
        // animate;
        for (int ii = passCD; ii > 0; ii--)
        {
            data1.transform.localPosition = Vector3.Lerp(data1.transform.localPosition, new Vector3(data1.transform.localPosition.x, checkTrit.transform.localPosition.y, data1.transform.localPosition.z), (float)(passCD - ii) / passCD);
            data2.transform.position = Vector3.Lerp(data2.transform.position, new Vector3(data1.transform.position.x, data2.transform.position.y, data1.transform.position.z), (float)(passCD - ii) / passCD);
            ring.transform.position = checkTrit.transform.position;
            yield return new WaitForFixedUpdate();
        }

        // On complete -> merge;
        data1.transform.localPosition = new Vector3(data1.transform.localPosition.x, checkTrit.transform.localPosition.y, data1.transform.localPosition.z);
        data2.transform.position = new Vector3(data1.transform.position.x, data2.transform.position.y, data1.transform.position.z);
        ring.transform.position = checkTrit.transform.position;

        data2.RemoveTritAt(data2.tritArr.Count - 1);
        Destroy(ring.gameObject);

        for (int ii = 0; ii < data2.tritArr.Count; ii++)
        {
            data1.tritArr.Insert(0, data2.tritArr[ii]);
            data2.tritArr[ii].transform.parent = data1.transform;
            data2.tritArr[ii].parent = data1;
            data1.dataArr.Insert(0, 0);
        }
        data2.tritArr.Clear();
        data2.dataArr.Clear();
        data1.UpdateLabel();
        data2.AutoDestroy();

        data1.transform.localPosition = Vector3.zero;
        data1.tritArr[0].transform.localPosition = Vector3.zero;
        for (int jj = 1; jj < data1.tritArr.Count; jj++)
        {
            data1.tritArr[jj].transform.localPosition = new Vector3(0f, data1.tritArr[jj - 1].transform.localPosition.y + data1.exD, 0f);
        }

        data1.Toggle(false, Settings.countDown);

        Return();

    }

    IEnumerator Rise(int passCD)
    {
        // animate;
        for (int ii = passCD; ii > 0; ii--)
        {
            ring.transform.position = Vector3.Lerp(ring.transform.position, checkTrit.transform.position, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete: check next level;
        checkLevel++;
        checkTrit = data2.tritArr[checkLevel];

        ring.transform.position = checkTrit.transform.position;
        Checker(passCD);
    }


}