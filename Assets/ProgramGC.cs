using System.Collections.Generic;
using Function;
using Items;
using Object;
using UnityEngine;

/* PROGRAM Graphical Controller
 *
 *
 */


public class ProgramGC : MonoBehaviour
{
    // Persistent Objects;
    public ProgramSC psc;
    public FunctionDeclGC sysIO;
    public TextBox label;

    // State Vars;
    public bool exp;

    // Calibration Vars;
    float helR = 20f;
    float helD = 15f;

    public Vector3 openPosition = Vector3.zero;
    public Vector3 closedPosition = Vector3.zero;

    public List<ObjectGC> objStack = new();

    // INIT Functions;
    public void InitGC()
    {
        // create obj to obj references for grouping;
        LoadObjToObjReferences();
        SortAllObjByConnectivity();

        sysIO = psc.MainFunction.fdgc;
        sysIO.ioFunct.sysIOPSC = psc;
    }

    public void BuildProgram()
    {
        sysIO.BuildFunction();
        sysIO.ioFunct.FullSize(true, null);

        // hide sysIO elements;
        foreach (Polygon ma in sysIO.ioFunct.machineModels)
            ma.rend.gameObject.SetActive(false);
        sysIO.ioFunct.backModels[0].gameObject.SetActive(false);
        sysIO.ioFunct.returnWP.Show(false, false);
        sysIO.ioFunct.internalLinks[0].Show(false, false);
        sysIO.ioFunct.inputWPs[0].transform.localPosition = Vector3.zero;

        // name program (remove ".txt");
        string progName = "";
        string temp = ".";
        char period = temp[0];
        foreach (char c in name)
            if (c != period)
                progName = progName + c;
            else
                break;

        // position label;
        label = Items.Items.NewText(progName, true, 40, TextAnchor.MiddleLeft, true);
        label.transform.SetParent(sysIO.transform, false);
        label.transform.Rotate(Vector3.up * 90f);
        label.transform.Translate(Vector3.right * 2f * Settings.globalScale);
    }

    // ACTION Functions;
    public void Explode(bool passExp, Animation anim)
    {
        // Helix explode pattern;
        exp = passExp;

        int count = 1;
        foreach (ObjectSC osc in psc.Objects)
        {
            osc.ogc.fromPosition = osc.transform.localPosition;
            if (exp)
            {
                // build all objects on explode;
                osc.ogc.BuildPublicObject();
                osc.ogc.Explode(false, null);
                osc.ogc.toPosition = new Vector3(-helR * Settings.globalScale * Mathf.Sin(count * 2f * Mathf.PI / 3f),
                    -count * helD * Settings.globalScale,
                    -helR * Settings.globalScale * Mathf.Cos(count * 2f * Mathf.PI / 3f));
                osc.ogc.transform.localRotation = Quaternion.AngleAxis(count * 120f, transform.up);
            }
            else
                osc.ogc.toPosition = new Vector3(0f, -count * 3f * Settings.globalScale, 0f);

            count++;
        }

        // Create link from each objG to SysIO;
        //     foreach (OBJGroup objG in objStack)
        //       objG.centerLink = Items.NewStraightLink(sysIO.ioFunct.returnWP, objG.centerWP, objG.transform);

        // load linkages;
        //psc.LC.LoadLinkagesFromAST(psc);

        // explode/collapse all objGroups from/to point or intermediate position;        
        if (anim != null)
        {
            anim.lerperList.Add(Exploder);
            anim.onCompleteList.Add(ExplodeComplete);
        }
        else
        {
            Exploder(1f);
            ExplodeComplete();
        }
    }

    void ExplodeComplete()
    {
        foreach (ObjectSC osc in psc.Objects)
            if (!exp)
                osc.ogc.DestroyObject();
            else
                osc.ogc.RetractComplete();

        // hide objGs on collapse;
        //     if (!exp)
        //       foreach (OBJGroup objG in objStack)
        //          objG.Show(false);
    }

    public void Exploder(float lerp)
    {
        // lerp between open/closed positions;

        foreach (ObjectSC osc in psc.Objects)
            osc.ogc.Retractor(lerp);


        /*
        if (exp) {
            sysIO.transform.localPosition = Vector3.Lerp(closedPosition, openPosition, lerp);
            foreach (OBJGroup objG in objStack)
                objG.transform.localPosition = Vector3.Lerp(objG.closedPosition, objG.openPosition, lerp);
        }
        else {
            sysIO.transform.localPosition = Vector3.Lerp(openPosition, closedPosition, lerp);
            foreach (OBJGroup objG in objStack)
                objG.transform.localPosition = Vector3.Lerp(objG.openPosition, objG.closedPosition, lerp);
        }

        // update center links;
        foreach (OBJGroup objG in objStack)
            objG.centerLink.UpdateLink(false);
*/
    }

    public void ClearInstances(bool keepTally)
    {
        // clear out all FC instances in each Obj;
        ObjectGC tempObj;
        ExprListGC tempF;
        List<FunctionDeclGC> objFCs;
        foreach (ObjectSC osc in psc.Objects)
        {
            tempObj = osc.ogc;
            objFCs = new List<FunctionDeclGC>();
            objFCs.AddRange(tempObj.pubMem.fdgcList);
            objFCs.AddRange(tempObj.privMem.fdgcList);
            foreach (FunctionDeclGC fC in objFCs)
            foreach (Monad mon in fC.monadList)
                if (mon.built && mon.tag == "FUNCT")
                {
                    tempF = mon.GetComponent<ExprListGC>();
                    tempF.StopCycle();
                    foreach (GameObject go in tempF.Clones)
                        Destroy(go);
                    tempF.Clones.Clear();
                    if (tempF.gameObject.activeInHierarchy)
                        tempF.StartCoroutine(tempF.SetState(1, 0));

                    if (!keepTally)
                        mon.tally = 0;
                }
        }
    }

    public void SyncClock()
    {
        // catch up to current state;
        ObjectGC tempObj;
        foreach (ObjectSC osc in psc.Objects)
        {
            tempObj = osc.ogc;
            foreach (FunctionDeclGC fC in tempObj.pubMem.fdgcList)
            foreach (Monad mon in fC.monadList)
                if (mon.built && mon.tag == "FUNCT")
                    for (int jj = 0; jj < fC.tally; jj++)
                        mon.GetComponent<ExprListGC>().SmartClone();

            foreach (FunctionDeclGC fC in tempObj.privMem.fdgcList)
            foreach (Monad mon in fC.monadList)
                if (mon.built && mon.tag == "FUNCT")
                    for (int jj = 0; jj < fC.tally; jj++)
                        mon.GetComponent<ExprListGC>().SmartClone();
        }
    }

    // REFERENCE Functions;
    void LoadObjToObjReferences()
    {
        // traverse program and create references for each object to object connection;
        foreach (ObjectSC obj in psc.Objects)
        foreach (FunctionDeclSC fsc in obj.Functions)
        foreach (var dependency in fsc.Deps)
            if (dependency.Value is FunctionDeclSC)
            {
                //   if (dependency.Key.GetComponent<CallGC>().ioFunct.parentFDGC.parentObj != dependency.Value.GetComponent<FunctionDeclGC>().parentObj)
                //      dependency.Key.GetComponent<CallGC>().ioFunct.parentFDGC.parentObj.extObjs.Add(dependency.Value.GetComponent<FunctionDeclGC>().parentObj);
            }

        // score the connectivity of each obj;
        List<ObjectGC> accountedObjs;
        ObjectGC obj1;
        foreach (ObjectSC objSC in psc.Objects)
        {
            accountedObjs = new List<ObjectGC>();
            obj1 = objSC.GetComponent<ObjectGC>();
            foreach (ObjectGC obj2 in obj1.extObjs)
            {
                if (!accountedObjs.Contains(obj2))
                {
                    obj1.uniqueScore++;
                    accountedObjs.Add(obj2);
                }
            }
        }
    }

    void SortAllObjByConnectivity()
    {
        ObjectGC obj1;
        ObjectGC obj2;
        for (int ii = 0; ii < psc.Objects.Count - 1; ii++)
        {
            obj1 = psc.Objects[ii].ogc;
            obj2 = psc.Objects[ii + 1].ogc;

            if (obj2.uniqueScore > obj1.uniqueScore)
            {
                psc.Objects[ii] = obj2.osc;
                psc.Objects[ii + 1] = obj1.osc;
                if (ii > 0)
                    ii -= 2;
            }
        }
    }

    void RecursiveCheckActive(FunctionDeclGC passFC)
    {
        foreach (CallGC callF in passFC.callList)
        {
            if (callF.receiverIO && callF.receiverIO.parentFDGC.inactive)
            {
                callF.receiverIO.parentFDGC.inactive = false;
                callF.receiverIO.parentFDGC.SetState(1, 0);
                RecursiveCheckActive(callF.receiverIO.parentFDGC);
            }
        }
    }

    void GreyOutUnused()
    {
        // grey out unused functions;
        CallGC caller;
        foreach (var dependency in psc.MainFunction.Deps)
        {
            caller = dependency.Key.GetComponent<CallGC>();
            caller.ioFunct.parentFDGC.inactive = false;
            caller.ioFunct.parentFDGC.SetState(1, 0);
            caller.receiverIO.parentFDGC.inactive = false;
            caller.receiverIO.parentFDGC.SetState(1, 0);
            RecursiveCheckActive(caller.receiverIO.parentFDGC);
        }
    }
}