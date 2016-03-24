using UnityEngine;
using UnityEngine.UI;

/* Static class for procedurally generating GameObjects and Scripts;
*/

public static class Items {

    public static StraightLink NewStraightLink(Waypoint from, Waypoint to, Transform parent) {
        GameObject linkGO = new GameObject();
        linkGO.tag = "LINK";
        linkGO.name = linkGO.tag;
        linkGO.transform.SetParent(parent, false);

        // add link;
        StraightLink newLink = linkGO.AddComponent<StraightLink>();
        newLink.straightLink = true;
        newLink.From = from;
        newLink.To = to;
        from.refLinks.Add(newLink);
        to.refLinks.Add(newLink);

        //    Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
        GameObject firstLinkGO = GameObject.Instantiate(Shapes.quad.gameObject);
        firstLinkGO.SetActive(true);
        Polygon firstLink = firstLinkGO.GetComponent<Polygon>();
        firstLinkGO.transform.localScale = new Vector3(newLink.LW * .5f, newLink.LW * .5f, newLink.LW * .5f);
        firstLink.name = "BaseLink";
        newLink.Clones.Add(firstLink);
        firstLink.GetComponent<Polygon>().rend.material.color = Settings.linkOffColor;
        firstLink.transform.SetParent(linkGO.transform, false);

        return newLink;
    }

    public static CircleLink NewCircleLink(Waypoint from, Waypoint to, MonoBehaviour center, Transform parent) {
        GameObject linkGO = new GameObject();
        linkGO.tag = "LINK";
        linkGO.name = linkGO.tag;

        // add link;
        CircleLink newLink = linkGO.AddComponent<CircleLink>();
        if (center.GetComponent<OBJ>())
            newLink.center = center.GetComponent<OBJ>();
        else if (center.GetComponent<IOFunct>())
            newLink.placeHolder = center.GetComponent<IOFunct>();
        newLink.From = from;
        newLink.To = to;
        from.refLinks.Add(newLink);
        to.refLinks.Add(newLink);
        newLink.transform.parent = parent;

        // newLink.Init();
        GameObject firstLinkGO = new GameObject();
        firstLinkGO.name = "BaseLink";
        firstLinkGO.transform.parent = linkGO.transform;

        Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
        newLink.Clones.Add(firstLink);

        AddMesh(firstLinkGO, firstLink, false);

        firstLink.rend = firstLink.GetComponent<Renderer>();
        firstLink.rend.material.color = Settings.linkOffColor;

        return newLink;
    }

    public static LinkGroup NewLinkGroup(string name) {
        GameObject go = new GameObject();
        go.name = name;
        go.tag = "LINKGROUP";
        return go.AddComponent<LinkGroup>();
    }

    public static Socket NewSocket() {
        GameObject ringGO = new GameObject();
        ringGO.tag = "SOCKET";
        ringGO.name = "SOCKET[INT]";

        // add link;
        Socket newSocket = (Socket)ringGO.AddComponent<Socket>();
        newSocket.type = "INT";
        AddMesh(ringGO, (Polygon)newSocket, false);

        newSocket.rend = newSocket.GetComponent<Renderer>();
        newSocket.GetComponent<Renderer>().material.color = Settings.linkOffColor;

        return newSocket;
    }

    public static Waypoint NewWaypoint(bool inpRet, string passName, bool drawName) {
        GameObject wpGO = new GameObject();
        wpGO.tag = "WAYPOINT";
        wpGO.name = passName;
        Waypoint newWP = wpGO.AddComponent<Waypoint>();
        if (inpRet) {
            //newWP.DrawHandles();
            if (drawName)
                newWP.DrawName(passName);
        }
        return newWP;
    }

    public static DataVec NewData(GameObject dataGO, int passNum) {
        // create VAR;
        dataGO.tag = "DATA";
        dataGO.name = "DATA[INT]:" + passNum.ToString();
        DataVec newDV = dataGO.AddComponent<DataVec>();
        newDV.type = "INT";
        newDV.SetDec(passNum);
        newDV.Toggle(false, 0);
        return newDV;
    }

    public static ArrayVec NewArray(int length) {
        GameObject arrayGO = new GameObject();
        arrayGO.tag = "ARRAY";
        arrayGO.name = "Array[INT]";
        ArrayVec arrayVec = arrayGO.AddComponent<ArrayVec>();
        arrayVec.AddInps(length);
        arrayVec.Toggle(false, 0);
        return arrayVec;
    }

    public static FunctCont NewFunctCont(GameObject functContGO, string name, bool baseFC) {
        // create Function Container;
        functContGO.tag = "FUNCTCONT";
        functContGO.name = name;
        FunctCont functCont = functContGO.AddComponent<FunctCont>();

        functCont.baseFC = baseFC;
        functCont.AddIO();
        return functCont;
    }

    public static Function NewFunct(GameObject newGO, string functName, bool baseF, int numInp) {
        newGO.tag = "FUNCT";

        if (functName == "+")
            functName = "ADD";
        else if (functName == "-")
            functName = "SUB";
        else if (functName == "*")
            functName = "MULT";
        else if (functName == "%")
            functName = "MOD";
        else if (functName == "comp")
            functName = "COMP";

        newGO.name = functName;
        if (functName == "IO")
            newGO.AddComponent<IOFunct>();
        else if (functName == "ADD")
            newGO.AddComponent<AddFunct>();
        else if (functName == "SUB")
            newGO.AddComponent<SubFunct>();
        else if (functName == "MULT")
            newGO.AddComponent<MultFunct>();
        else if (functName == "MOD")
            newGO.AddComponent<ModFunct>();
        else if (functName == "COMP")
            newGO.AddComponent<CompFunct>();
        else if (functName == "CALL") {
            CallFunct newCall = newGO.AddComponent<CallFunct>();
            newCall.AddInpWPs(numInp);
        }
        else
            throw new System.NotImplementedException();

        Function newF = (Function)newGO.transform.GetComponent<Function>();
        newF.baseF = baseF;
        newF.InitContGOs();
        newF.DrawBase();
        newF.DrawMachinery();
        newF.StartCoroutine(newF.SetState(1, 0));
        return newF;
    }

    public static OBJ NewObj(GameObject newObjGO, string passName) {
        newObjGO.name = passName;
        newObjGO.tag = "OBJECT";

        OBJ newObj = (OBJ)newObjGO.AddComponent<OBJ>();

        newObj.label.Set(passName);
        return newObj;
    }

    public static OBJGroup NewObjGroup() {
        GameObject newObjGroupGO = new GameObject();
        newObjGroupGO.tag = "OBJECTGROUP";
        OBJGroup objGroup = newObjGroupGO.AddComponent<OBJGroup>();

        return objGroup;
    }

    public static Polygon NewPoly(bool collider) {
        GameObject newPolyGO = new GameObject();
        newPolyGO.tag = "POLYGON";
        newPolyGO.name = "Polygon";

        Polygon newPoly = (Polygon)newPolyGO.AddComponent<Polygon>();
        AddMesh(newPolyGO, newPoly, collider);
        newPoly.rend = newPolyGO.GetComponent<Renderer>();

        return newPoly;
    }

    static void AddMesh(GameObject polyGO, Polygon basePoly, bool collider) {
        // add mesh;
        MeshFilter filter = polyGO.AddComponent(typeof(MeshFilter)) as MeshFilter;
        Mesh msh = new Mesh();
        filter.mesh = msh;
        polyGO.AddComponent(typeof(MeshRenderer));
        polyGO.transform.GetComponent<Renderer>().material = Settings.mainMat;
        polyGO.transform.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        polyGO.transform.GetComponent<Renderer>().receiveShadows = false;
        polyGO.transform.GetComponent<Renderer>().useLightProbes = false;
        basePoly.meshFilter = filter;
        if (collider) {
            // ..... mesh colliders are creating invalid geometry when scaled to zero...;
            // ..... "cleaning the mesh failed"...;
            // add collider;

            MeshCollider col = (MeshCollider)polyGO.AddComponent(typeof(MeshCollider));
            col.sharedMesh = msh;
            basePoly.meshCollider = col;
        }

    }

    public static BoxCollider AddBoxCollider(GameObject passGO) {

        BoxCollider boxCol = passGO.AddComponent<BoxCollider>();
        boxCol.isTrigger = true;

        return boxCol;
    }

    public static BoundingBox NewBoundingBox() {
        GameObject boundingGO = new GameObject();
        AddBoxCollider(boundingGO);
        boundingGO.name = "BoundingBox";
        BoundingBox bounding = boundingGO.AddComponent<BoundingBox>();
        return bounding;

    }

    public static Canvas AddCanvas(GameObject passGO, RenderMode passMode) {
        Canvas can = passGO.AddComponent<Canvas>();
        can.renderMode = passMode;

        passGO.AddComponent<CanvasScaler>();
        passGO.AddComponent<GraphicRaycaster>();

        return can;
    }

    public static TextBox NewText(string passText, bool mainF, int fontSize, TextAnchor align, bool addCanvas) {
        GameObject textBoxGO = new GameObject();
        TextBox textBox = textBoxGO.AddComponent<TextBox>();
        textBox.cam = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>().cam;

        if (addCanvas) {
            Canvas can = AddCanvas(textBoxGO, RenderMode.WorldSpace);
            can.GetComponent<RectTransform>().pivot = new Vector2(0f, .5f);
            ContentSizeFitter csf = can.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        
        textBox.transform.Rotate(Vector3.right * 90f);
        textBox.tag = "TEXTBOX";

        Text text = textBoxGO.AddComponent<Text>();
        textBox.text = text;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextMaxSize = 1000;
        text.resizeTextMinSize = 1;
        float fontMult;
        if (mainF) {            
            text.font = Settings.mainFont;
            text.material = Settings.mainFontMat;
            text.color = Settings.mainFontColor;
            fontMult = Settings.mainSizeMult;
            if (Settings.Theme == "ZION") {
                Outline oL = textBoxGO.AddComponent<Outline>();
                oL.effectColor = Color.black;
                oL.effectDistance = new Vector2(8f, 8f);
            }
        }
        else {
            textBox.mainFont = false;
            text.font = Settings.secFont;
            text.material = Settings.mainFontMat;
            text.color = Settings.secFontColor;
            fontMult = Settings.secSizeMult;
        }
        text.alignment = align;
        textBox.Set(passText);
        text.fontSize = System.Convert.ToInt16((float)fontSize * fontMult * 10f);
        float sclr = 1f * Settings.globalScale;
        if (text.fontSize > 400)
            sclr = ((float)text.fontSize / 400f) * Settings.globalScale;

        textBox.transform.localScale = new Vector3(.01f * sclr, .01f * sclr, .01f * sclr);
        return textBox;
    }

}
