using System;
using Function;
using Function.Machine;
using Links;
using Object;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Vector;

/* Static class for procedurally generating GameObjects and Scripts;
*/

namespace Items
{
    public static class Items
    {
        public static StraightLink NewStraightLink(Waypoint from, Waypoint to, Transform parent)
        {
            GameObject linkGO = new()
            {
                tag = "LINK"
            };
            linkGO.name = linkGO.tag;
            linkGO.transform.SetParent(parent, false);

            // add link;
            StraightLink newLink = linkGO.AddComponent<StraightLink>();
            newLink.straightLink = true;
            newLink.From = from;
            newLink.To = to;
            from.mySendLinks.Add(newLink);
            to.myReceiveLinks.Add(newLink);
            from.refLinks.Add(newLink);
            to.refLinks.Add(newLink);

            //    Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
            GameObject firstLinkGO = UnityEngine.Object.Instantiate(Shapes.quad.gameObject);
            firstLinkGO.SetActive(true);
            Polygon firstLink = firstLinkGO.GetComponent<Polygon>();
            firstLinkGO.transform.localScale = new Vector3(newLink.LW * .5f, newLink.LW * .5f, newLink.LW * .5f);
            firstLink.name = "BaseLink";
            newLink.Clones.Add(firstLink);
            firstLink.colorList = newLink.colorList;
            firstLink.SetState(1, 0);
            firstLink.transform.SetParent(linkGO.transform, false);

            return newLink;
        }

        public static CircleLink NewCircleLink(Waypoint from, Waypoint to, MonoBehaviour center, Transform parent)
        {
            GameObject linkGO = new()
            {
                tag = "LINK"
            };
            linkGO.name = linkGO.tag;

            // add link;
            CircleLink newLink = linkGO.AddComponent<CircleLink>();
            if (center.GetComponent<ObjectGC>())
                newLink.center = center.GetComponent<ObjectGC>();
            else if (center.GetComponent<IOGC>())
                newLink.placeHolder = center.GetComponent<IOGC>();
            newLink.From = from;
            newLink.To = to;
            from.mySendLinks.Add(newLink);
            to.myReceiveLinks.Add(newLink);
            from.refLinks.Add(newLink);
            to.refLinks.Add(newLink);
            newLink.transform.SetParent(parent, false);

            // newLink.Init();
            GameObject firstLinkGO = new()
            {
                name = "BaseLink"
            };
            firstLinkGO.transform.SetParent(linkGO.transform, false);

            Polygon firstLink = firstLinkGO.AddComponent<Polygon>();
            newLink.Clones.Add(firstLink);

            AddMesh(firstLinkGO, firstLink, false);

            firstLink.rend = firstLink.GetComponent<Renderer>();
            firstLink.colorList = newLink.colorList;
            firstLink.SetState(1, 0);

            return newLink;
        }

        public static LinkGroup NewLinkGroup(string name)
        {
            GameObject go = new()
            {
                name = name,
                tag = "LINKGROUP"
            };
            return go.AddComponent<LinkGroup>();
        }

        public static Socket NewSocket()
        {
            GameObject ringGO = new()
            {
                tag = "SOCKET",
                name = "SOCKET[INT]"
            };

            // add link;
            Socket newSocket = ringGO.AddComponent<Socket>();
            newSocket.type = "INT";
            AddMesh(ringGO, newSocket, false);

            newSocket.rend = newSocket.GetComponent<Renderer>();
            newSocket.GetComponent<Renderer>().material.color = Settings.linkOffColor;

            return newSocket;
        }

        public static Waypoint NewWaypoint(bool drawPoint, string passName, bool drawName)
        {
            GameObject wpGO = new()
            {
                tag = "WAYPOINT",
                name = passName
            };
            Waypoint newWP = wpGO.AddComponent<Waypoint>();
            if (drawPoint)
                newWP.DrawPoint();

            if (drawName)
                newWP.DrawName();

            return newWP;
        }

        public static DataVec NewData(GameObject dataGO, int passNum)
        {
            // create VAR;
            dataGO.tag = "DATA";
            dataGO.name = "INT:" + passNum;
            DataVec newDV = dataGO.AddComponent<DataVec>();
            newDV.type = "INT";
            newDV.value = passNum;
            return newDV;
        }

        public static ArrayVec NewArray(int length)
        {
            GameObject arrayGO = new()
            {
                tag = "ARRAY",
                name = "Array[INT]"
            };
            ArrayVec arrayVec = arrayGO.AddComponent<ArrayVec>();
            arrayVec.AddInps(length);
            arrayVec.Toggle(false, 0);
            return arrayVec;
        }

        public static GameObject NewProg()
        {
            GameObject newProgGO = new()
            {
                tag = "PROGRAM"
            };

            ProgramSC psc = newProgGO.AddComponent<ProgramSC>();
            ProgramGC pgc = newProgGO.AddComponent<ProgramGC>();

            psc.pgc = pgc;
            pgc.psc = psc;

            // Set persistent vars;
            psc.primeEnv = GameObject.FindGameObjectWithTag("PRIMEENV").GetComponent<PrimeEnv>();
            psc.LC = newProgGO.AddComponent<LinkController>();

            return newProgGO;
        }

        public static GameObject NewObj()
        {
            GameObject newObjGO = new()
            {
                tag = "OBJECT"
            };

            ObjectSC osc = newObjGO.AddComponent<ObjectSC>();
            ObjectGC ogc = newObjGO.AddComponent<ObjectGC>();
            osc.LC = newObjGO.AddComponent<LinkController>();

            osc.ogc = ogc;
            ogc.osc = osc;

            //create public membrane;
            GameObject pubMemGO = new()
            {
                tag = "MEMBRANE",
                name = "PublicMembrane"
            };
            pubMemGO.transform.SetParent(newObjGO.transform, false);
            ogc.pubMem = pubMemGO.AddComponent<Membrane>();
            ogc.pubMem.pub = true;
            ogc.pubMem.parentObj = ogc;

            //create private membrane;
            GameObject privMemGO = new()
            {
                tag = "MEMBRANE",
                name = "PrivateMembrane"
            };
            privMemGO.transform.SetParent(ogc.transform, false);
            ogc.privMem = privMemGO.AddComponent<Membrane>();
            ogc.privMem.parentObj = ogc;

            //create nucleus;
            GameObject newNuc = new()
            {
                tag = "NUCLEUS",
                name = "Nucleus"
            };
            newNuc.transform.SetParent(ogc.transform, false);
            ogc.nucleus = newNuc.AddComponent<Nucleus>();
            ogc.nucleus.parentObj = ogc;


            return newObjGO;
        }

        public static GameObject NewFunctionDecl()
        {
            // create ExprListGC Container;
            GameObject fdGO = new()
            {
                tag = "FUNCTDECL"
            };

            FunctionDeclSC fdsc = fdGO.AddComponent<FunctionDeclSC>();
            FunctionDeclGC fdgc = fdGO.AddComponent<FunctionDeclGC>();
            fdsc.LC = fdGO.AddComponent<LinkController>();

            fdsc.fdgc = fdgc;
            fdgc.fdsc = fdsc;

            GameObject IOGO = new()
            {
                name = "IO",
                tag = "IO"
            };
            IOGC newIOGC = IOGO.AddComponent<IOGC>();
            fdgc.ioFunct = newIOGC;
            newIOGC.parentFDGC = fdgc;
            IOGO.transform.SetParent(fdGO.transform, false);

            return fdGO;
        }

        public static Polygon NewPoly(bool collider)
        {
            GameObject newPolyGO = new()
            {
                tag = "POLYGON",
                name = "Polygon"
            };

            Polygon newPoly = newPolyGO.AddComponent<Polygon>();
            AddMesh(newPolyGO, newPoly, collider);
            newPoly.rend = newPolyGO.GetComponent<Renderer>();

            return newPoly;
        }

        static void AddMesh(GameObject polyGO, Polygon basePoly, bool collider)
        {
            // add mesh;
            MeshFilter filter = polyGO.AddComponent(typeof(MeshFilter)) as MeshFilter;
            Mesh msh = new();
            filter.mesh = msh;
            polyGO.AddComponent(typeof(MeshRenderer));
            polyGO.transform.GetComponent<Renderer>().material = Settings.mainMat;
            polyGO.transform.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            polyGO.transform.GetComponent<Renderer>().receiveShadows = false;
            polyGO.transform.GetComponent<Renderer>().useLightProbes = false;
            basePoly.meshFilter = filter;
            if (collider)
            {
                // ..... mesh colliders are creating invalid geometry when scaled to zero...;
                // ..... "cleaning the mesh failed"...;
                // add collider;

                MeshCollider col = (MeshCollider)polyGO.AddComponent(typeof(MeshCollider));
                col.sharedMesh = msh;
                basePoly.meshCollider = col;
            }
        }

        public static BoxCollider AddBoxCollider(GameObject passGO)
        {
            BoxCollider boxCol = passGO.AddComponent<BoxCollider>();
            boxCol.isTrigger = true;

            return boxCol;
        }

        public static BoundingBox NewBoundingBox()
        {
            GameObject boundingGO = new();
            AddBoxCollider(boundingGO);
            boundingGO.name = "BoundingBox";
            boundingGO.tag = "BOUNDINGBOX";

            BoundingBox bounding = boundingGO.AddComponent<BoundingBox>();
            bounding.boxCol = boundingGO.GetComponent<BoxCollider>();
            bounding.boxCol.isTrigger = true;

            return bounding;
        }

        public static Canvas AddCanvas(GameObject passGO, RenderMode passMode)
        {
            Canvas can = passGO.AddComponent<Canvas>();
            can.renderMode = passMode;

            passGO.AddComponent<CanvasScaler>();
            passGO.AddComponent<GraphicRaycaster>();

            return can;
        }

        public static TextBox NewText(string passText, bool mainF, int fontSize, TextAnchor align, bool addCanvas)
        {
            GameObject textBoxGO = new();
            TextBox textBox = textBoxGO.AddComponent<TextBox>();

            if (addCanvas)
            {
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
            if (mainF)
            {
                text.font = Settings.mainFont;
                text.material = Settings.mainFontMat;
                text.color = Settings.mainFontColor;
                fontMult = Settings.mainSizeMult;
                if (Settings.Theme == "ZION")
                {
                    Outline oL = textBoxGO.AddComponent<Outline>();
                    oL.effectColor = Color.black;
                    oL.effectDistance = new Vector2(8f, 8f);
                }
            }
            else
            {
                textBox.mainFont = false;
                text.font = Settings.secFont;
                text.material = Settings.mainFontMat;
                text.color = Settings.secFontColor;
                fontMult = Settings.secSizeMult;
            }

            text.alignment = align;
            textBox.Set(passText);
            text.fontSize = Convert.ToInt16(fontSize * fontMult * 10f);
            var sclr = 1f * Settings.globalScale;
            if (text.fontSize > 400)
                sclr = text.fontSize / 400f * Settings.globalScale;

            textBox.transform.localScale = new Vector3(.01f * sclr, .01f * sclr, .01f * sclr);
            return textBox;
        }
    }
}