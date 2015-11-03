using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public struct FunctParam {
    // Parameters required to build a function;
    public string name;
    public int parentInd;
    public int wpInd;
    public int numInp;
    public FunctParam(string passName, int passParentInd, int passWPInd, int passNumInp) {
        name = passName;
        parentInd = passParentInd;
        wpInd = passWPInd;
        numInp = passNumInp;
    }
}

/* FUNCTION CONTAINER is a container for sets of Functions;
 * Total height and position of IO function is controlled. 
 * Organizes functions in patterend arrangement;
 * Cloned fC's are stacked on one another to simulate call stacks in functional or OOP;
 */

public class FunctCont : MonoBehaviour {

    // Persistent Objects;
    public List<Monad> monadList = new List<Monad>(); // all computable monads in fC (no data);
    public List<FunctCont> functCStack = new List<FunctCont>(); // call stack of clone fCs;
    public FunctCont parentFC; // if cloned -> base fC;
    public Membrane parentMem; // if cloned -> base mem;
    public OBJ parentObj;
    public IOFunct ioFunct;

    // State vars;
    int state;
    public bool exp = false; // functionC is collapsed or exploded;
    public bool baseFC;
    float H; // height of function (z);
    bool hDet = false;

    // Animation vars;    
    float currLerp = 0f; // reference for LFC function;
    int currCD = 0;
    Coroutine Exploding;
    bool pauseExp;
    float pauseLerp;
    int pauseCD;

    // Calibration vars;
    float stackD = 3f;

    // INIT Functions;
    void Start() {
        // activate or deactivate waypoints on start;
        if (baseFC) {
            foreach (Monad funct in monadList) {
                foreach (Waypoint way in funct.inputWPs) {
                    if (way.hasHandles) {
                        way.Show(true, !baseFC, false);
                    }
                }
                if (funct.returnWP) {
                    if (funct.returnWP.hasHandles) {
                        funct.returnWP.Show(true, false, funct.name == "IO");
                    }
                }
            }

            // hide all sub functions;
            SetState(1, 0);
            ShowAll(false);
        }

        StartCoroutine(DelayAction());
    }

    IEnumerator DelayAction() {
        yield return new WaitForEndOfFrame();
        // Major Kludge -> adding all waypoint labels at start causes crash somewhere;
        foreach (Monad funct in monadList) {
            foreach (Waypoint way in funct.inputWPs) {
                way.AddName();
                if (funct.name == "IO") {
                    way.OrientName(1);
                    way.Show(true, !baseFC, false);
                }
                else {
                    way.OrientName(0);
                }
            }
            if (funct.returnWP) {
                funct.returnWP.AddName();
            }
            if (funct.name == "IO") {
                funct.returnWP.OrientName(1);
            }
            else {
                if (funct.returnWP) {
                    funct.returnWP.OrientName(0);
                }
            }
        }
    }

    public void LoadFunctFromString(string functBlock) {
        // Load function data;
        functBlock = StringParse.ChopLine(functBlock); // eliminate first line;

        // Inputs;
        string inpLine = StringParse.TextAfterChar(StringParse.GetLine(functBlock, "Inputs"), ":");
        if (inpLine != ";") {
            List<string> inputs = StringParse.ParseCommaString(inpLine);
            for (int ii = 0; ii < inputs.Count; ii++) {
                ioFunct.AddInput(inputs[ii].ToString());
            }
        }

        // Functions;
        List<FunctParam> loadList = new List<FunctParam>();
        string[] functLine;
        string listBlock = StringParse.Block(functBlock, "List", "/List");
        listBlock = StringParse.ChopLine(listBlock);
        while (listBlock.Contains(",")) {
            // Debug.Log(StringParse.FirstLine(listBlock));
            functLine = StringParse.ParseFunctParam(StringParse.FirstLine(listBlock));
            loadList.Add(new FunctParam(functLine[0], int.Parse(functLine[1]), int.Parse(functLine[2]), int.Parse(functLine[3])));
            listBlock = StringParse.ChopLine(listBlock);
        }

        functBlock = StringParse.ChopBlock(functBlock, "/List;\r\n");
        LoadFunction(loadList);

        // Literals;
        loadList.Clear();        
        string literalBlock = StringParse.Block(functBlock, "Literal", "/Literal");
        if (literalBlock != "") {
            literalBlock = StringParse.ChopLine(literalBlock);
            while (literalBlock.Contains(",")) {
                functLine = StringParse.ParseFunctParam(StringParse.FirstLine(literalBlock));
                loadList.Add(new FunctParam(functLine[0], int.Parse(functLine[1]), int.Parse(functLine[2]), int.Parse(functLine[3])));
                literalBlock = StringParse.ChopLine(literalBlock);
            }

            functBlock = StringParse.ChopBlock(functBlock, "/Literal;\r\n");
            LoadData(loadList);
        }

        // Links;
        string linksBlock = StringParse.Block(functBlock, "Links", "/Links");
        List<int> links;
        if (linksBlock != "") {
            linksBlock = StringParse.ChopLine(linksBlock);
            while (linksBlock.Contains(",")) {
                links = StringParse.StringToInt(StringParse.ParseCommaString(StringParse.FirstLine(linksBlock)));

                // split an input in IO;
                if (links[1] > 0) {
                    LinkInputs(monadList[links[0]].inputWPs[links[1]], monadList[links[2]].inputWPs[links[3]]);
                }
                else {
                    LinkInputs(monadList[links[0]].returnWP, monadList[links[2]].inputWPs[links[3]]);

                }

                linksBlock = StringParse.ChopLine(linksBlock);
            }

            functBlock = StringParse.ChopBlock(functBlock, "/Links;\r\n");
        }
    }    

    void LinkInputs(Waypoint inp1, Waypoint inp2) {
        Link link = Items.NewLink(baseFC);
        link.transform.parent = transform;
        ioFunct.InpLinks.Add(link); // add link to main list;

        // link between new inpWP and requesting wp;
        link.LinkAB(inp1, inp2);
        inp2.labelText.Text = inp1.labelText.Text;

        // thread link up through each parent function;
        link.Thread(inp2.parent);

    }

    void LoadFunction(List<FunctParam> loadList) {
        foreach (FunctParam loadF in loadList) {
            // create and add function to parent function at waypoint type Input;
            if (loadF.name != "ARRAY") {
                AddFunct(Items.NewFunct(loadF.name, baseFC, loadF.numInp), monadList[loadF.parentInd].inputWPs[loadF.wpInd]);
            }
            else {
                // add array;
                AddVec(Items.NewArray(loadF.numInp), monadList[loadF.parentInd].inputWPs[loadF.wpInd]);
            }
        }
    }

    void LoadData(List<FunctParam> loadList) {
        foreach (FunctParam loadF in loadList) {
            // Add a data container with a value to specified waypoint;
            AddVec(Items.NewData(int.Parse(loadF.name)), monadList[loadF.parentInd].inputWPs[loadF.wpInd]);
        }
    }

    // ACTION Functions;
    public FunctCont Clone() {
        // create clone fC;
        FunctCont cloneFC = Items.NewFunctCont(name + "_" + (functCStack.Count + 1).ToString(), false);        
        if (!parentFC) { 
            // this is base level;
            cloneFC.parentFC = this; // this is base level;
            functCStack.Add(cloneFC);
            cloneFC.transform.parent = transform;
        }
        else {
            // set to base level;
            cloneFC.parentFC = parentFC; 
            parentFC.functCStack.Add(cloneFC);
            cloneFC.transform.parent = parentFC.transform;
        }        
        cloneFC.parentObj = parentObj;
        cloneFC.parentMem = parentMem;        
        cloneFC.transform.localPosition = Vector3.zero;
        cloneFC.transform.localRotation = Quaternion.Euler(Vector3.zero);
        cloneFC.ioFunct.transform.localPosition = ioFunct.transform.localPosition;

        // clone each monad;
        foreach (Monad moand in monadList) {
            if (moand.GetComponent<Function>()) {
                moand.GetComponent<Function>().Clone(cloneFC, 0);
            }
        }

        // clone inputs and links in IO;
        int count = 0;
        Link newInpL;
        Waypoint newInpWP;
        Monad refF;
        Waypoint refWP;
        Monad cloneF;
        foreach (Waypoint inpWP in ioFunct.inputWPs) {
            if (count > 0) {
                newInpWP = cloneFC.ioFunct.AddInput(inpWP.name);
                foreach (Link sendL in inpWP.mySendLinks) {
                    newInpL = Items.NewLink(false);
                    cloneFC.ioFunct.InpLinks.Add(newInpL);
                    refWP = sendL.endWP;
                    refF = refWP.parent;
                    cloneF = cloneFC.monadList[monadList.IndexOf(refF)];
                    newInpL.LinkAB(newInpWP, cloneF.inputWPs[refF.inputWPs.IndexOf(refWP)]);
                    newInpL.Thread(cloneF);
                }
            }
            count++;
        }

        cloneFC.ShowAll(exp);

        // set explosion state based on base fC;
        cloneFC.ioFunct.StartCoroutine(cloneFC.ioFunct.ExpandInps(false, 0));
        cloneFC.Explode(exp, false, 0, false, false);

        // animate the stacked position of clone;
        StartCoroutine(StackExpand(Settings.countDown));

        return cloneFC;
    }

    public void AddFunct(Function passFunct, Waypoint attachWP) {
        monadList.Add(passFunct);
        passFunct.AttachTo(attachWP);

        if (passFunct.name == "CALL") {
            // attach and wait for IOLink to establish connection;
            parentMem.callFuncts.Add((CallFunct)passFunct);
        }

    }

    void AddVec(Vector vec, Waypoint attachWP) {
        if (attachWP.childFunct) {
            attachWP.childFunct.AutoDestroy();
        }
        if (vec.GetComponent<ArrayVec>()) {
            monadList.Add(vec);
            vec.AttachTo(attachWP);
            vec.localHomePos = Vector3.zero; // array is inside WP so no need to adjust pos;
        }

        attachWP.ReceiveVec(vec, 0);
        //funct.KillLink(way); // kill the input link that data is landing on;
    }

    public void AddIO() {
        // 0 - create IO Function;      
        ioFunct = (IOFunct)Items.NewFunct("IO", baseFC, 0);
        ioFunct.transform.parent = transform;
        ioFunct.StartCoroutine(ioFunct.SetState(1, 0));
        ioFunct.StartCoroutine(ioFunct.Toggle(true, 0));
        ioFunct.parentFunctCont = this;
        monadList.Add(ioFunct);
    }

    public void SetState(int passState, int passCD) {
        state = passState;
        ioFunct.StartCoroutine(ioFunct.SetState(state, passCD));
    }

    IEnumerator StackExpand(int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            StackExpander((float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        StackExpander(1f);
    }

    void StackExpander(float lerp) {
        // stack cloned fC's at default space;
        int stackCount = 1;
        foreach (FunctCont functC in functCStack) {
            functC.transform.localPosition = Vector3.Lerp(functC.transform.localPosition, new Vector3(0f, stackCount * stackD, 0f), lerp);
            stackCount++;
        }
    }

    void ShowAll(bool passShown) {
        foreach (Monad funct in monadList) {
            if (funct.name != "IO") {
                funct.Show(passShown);
                if (funct.name != "CALL") {
                    // show/hide recievelinks not in CallF's;
                    foreach (Waypoint wp in funct.inputWPs) {
                        if (wp.myReceiveLink) {
                            wp.myReceiveLink.Show(passShown);
                        }
                    }
                }
                else {
                    CallFunct tempCall = (CallFunct)funct;
                    if (tempCall.prelinked) {
                        foreach (Link sendL in tempCall.routeLinks) {
                            if (sendL) {
                                if (sendL.sendL) {
                                    sendL.Show(passShown);
                                }
                            }
                        }
                    }
                }
            }
        }

        foreach (FunctCont fc in functCStack) {
            foreach (Function funct2 in fc.monadList) {
                funct2.Show(passShown);
            }
        }
    }

    void ShowAllBounds(bool passShown) {
        foreach (Monad funct in monadList) {
            if (funct.name != "IO") {
                if (funct.boundingBox) {
                    funct.boundingBox.gameObject.SetActive(passShown);
                }
            }
        }

        foreach (FunctCont fc in functCStack) {
            foreach (Monad funct2 in fc.monadList) {
                if (funct2.boundingBox) {
                    funct2.boundingBox.gameObject.SetActive(passShown);
                }
            }
        }
    }

    // EXPLODE Functions;
    public void Explode(bool passExp, bool upMem, int passCD, bool reExp, bool setFanAng) {
        if (passExp == exp && passCD > 0) {
            return; // escape redundant explode call (unless it's instant - 0);
        }

        exp = passExp;
        currCD = passCD;
        if (exp) {
            if (!setFanAng) {
                ShowAll(true); // show on explode;
            }
            else {
                ShowAllBounds(true);
            }
        }

        // explode all sub functions;
        if (!reExp) {
            foreach (Monad funct in monadList) {
                funct.Explode(passExp, passCD);
            }
        }
        else {
            foreach (Monad funct in monadList) {
                funct.ResumeExplode();
            }
        }

        // check if mem needs updating and perform update on inputs / explode stack fC's
        if (ioFunct && upMem) {
            ioFunct.StartCoroutine(ioFunct.ExpandInps(passExp, passCD));
            foreach (FunctCont fc in functCStack) {
                fc.Explode(passExp, upMem, passCD, reExp, setFanAng);
            }
            parentMem.StartCoroutine(parentMem.Fan(passCD));
        }

        if (passCD > 0) {
            Exploding = StartCoroutine(IExplode(passCD, setFanAng));
        }
        else {
            Exploder(1f);
            if (!exp) {
                if (!setFanAng) {
                    ShowAll(false); // hide on collapse;            
                }
                else {
                    ShowAllBounds(false);
                }
            }
        }

    }

    IEnumerator IExplode(int passCD, bool setFanAng) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            currCD = ii;
            Exploder(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        Exploding = null;

        // on complete;
        Exploder(1f);
        if (!exp) {
            if (!setFanAng) {
                ShowAll(false); // hide on collapse;            
            }
            else {
                ShowAllBounds(false);
            }
        }

    }

    void Exploder(float lerp) {
        currLerp = lerp;
        foreach (Monad funct in monadList) {
            if (funct.name != "IO") {
                if (exp) {
                    // set to combed position;
                    funct.transform.localPosition = Vector3.Lerp(funct.transform.localPosition, funct.localHomePos, lerp);
                }
                else {
                    // set to collapsed possition;
                    Vector3 ioRouPos = ioFunct.inputWPs[0].transform.position;
                    funct.transform.position = Vector3.Lerp(funct.transform.position, new Vector3(ioRouPos.x, ioRouPos.y, ioRouPos.z), lerp);
                }
            }

            if (funct.name == "CALL") {
                // update all links as they are always visible;
                foreach (Waypoint wp in funct.inputWPs) {
                    if (wp.myReceiveLink) {
                        if (wp.myReceiveLink.gameObject.activeInHierarchy) {
                            wp.myReceiveLink.StartCoroutine(wp.myReceiveLink.UpdateLink());
                        }
                    }
                    if (wp.mySendLinks.Count > 0) {
                        foreach (Link sendL in wp.mySendLinks) {
                            if (sendL.gameObject.activeInHierarchy) {
                                sendL.StartCoroutine(sendL.UpdateLink());
                            }
                        }
                    }
                }
                if (funct.returnWP.myReceiveLink) {
                    funct.returnWP.myReceiveLink.StartCoroutine(funct.returnWP.myReceiveLink.UpdateLink());
                }
                if (funct.returnWP.mySendLinks.Count > 0) {
                    foreach (Link sendL in funct.returnWP.mySendLinks) {
                        if (sendL.gameObject.activeInHierarchy) {
                            sendL.StartCoroutine(sendL.UpdateLink()); //maybe;
                        }
                    }
                }
            }
        }

        // update IO input links;
        foreach (Link link in ioFunct.InpLinks) {
            if (link.gameObject.activeInHierarchy) {
                link.StartCoroutine(link.UpdateLink());
            }
        }

    }

    public void PauseExplode() {
        if (Exploding != null) {
            StopCoroutine(Exploding);
            //foreach (Function f in monadList) {
            //   f.PauseExplode();
            // }
        }
        pauseExp = exp;
        pauseCD = currCD;
        pauseLerp = currLerp;
    }

    public void ResumeExplode() {
        Explode(!pauseExp, false, 0, false, true);
        //exp = pauseExp;
        Exploder(pauseLerp);
        Explode(pauseExp, false, pauseCD, false, false);
    }

    // REFERENCE Functions;
    public float GetFCH() {
        // Gets accurate H info;
        // save current exp and CD -> then fully explode;
        if (hDet) {
            return H;
        }
        PauseExplode();
        Explode(true, false, 0, false, true);

        float zH = 0f;
        Vector3 temp;
        foreach (Monad f in monadList) {
            if (f.name != "IO") {
                temp = ioFunct.transform.InverseTransformPoint(f.transform.position);
                if (temp.z < zH) {
                    zH = temp.z;
                }
            }
        }

        // if function was mid animation -> continue animation / else fully set;
        ResumeExplode();

        H = Mathf.Abs(zH) + 15f; // add the hight of the lowestWP;
        hDet = true;

        return H;

    }

}
