using System.Collections;
using System.Collections.Generic;
using Function;
using Items;
using Object;
using Parser.Expr;
using UnityEngine;

/* WAYPOINT is reference point for a LinkContainer;
 * Waypoint will either be Input/Return (with handles) or Route with invisible point;
 *
 */

namespace Links
{
    public class Waypoint : MonoBehaviour
    {
        // Persistent Vars;
        // Construction objects;
        public Polygon point;
        public TextBox labelText;

        // external references;
        public Vector.Vector passenger; // current Data/Array that WP contains;
        public Monad childFunct;
        public List<Link> refLinks = new(); // linkCs that are depending on this;

        public StraightLink myIntObjLink; // Link between two objects;
        public CircleLink myMemLink; // Link on perimeter of membrane;
        public StraightLink myEscLink; // Link escaping Call Funct to membrane;
        public List<Link> myReceiveLinks = new(); // links that feeds WP;
        public List<Link> mySendLinks = new();

        // external routing references;
        public ObjectGC myObj; // if conduit -> reference ObjectGC;
        public Waypoint pairCond; // if conduit -> pair conduit;
        public Membrane parentMem; // if conduit/escape -> parent mem;
        public Waypoint myEscPair; // if escape -> function that is;
        public IOGC myReceiver;
        public IOGC myParentIO;
        public ObjectGC centObj;
        public bool escUp = true;
        public bool toNuc;
        public bool rhs;
        public GameObject myTipGroup;
        public FunctionDeclGC myEscFC;

        // bypass vars;
        public List<Waypoint> parentList;
        public Waypoint myTip;
        public int selfInd;
        public int extInd;
        public int intInd;

        // State Vars;
        int nameOrient; // 0 - internal / 1 - external;
        bool pointShown;
        bool labelShown;

        // Animation vars;
        public Vector3 homePos;
        public float currChord; // used to lerp escWP to position on mem;

        // Calibration Vars;
        public float smallR = Settings.tritD / 2f + 1f * Settings.globalScale;
        float r = Settings.tritD / 2f + 1f * Settings.globalScale;
        public float bigR = Settings.tritD + 1f * Settings.globalScale;
        Color[] colorList = new Color[3] { Settings.noColor, Settings.offColor, Settings.onColor };
        Quaternion[] orientations;

        //    TextAnchor[] alignments = new TextAnchor[2] { TextAnchor.MiddleLeft, TextAnchor.MiddleRight };

        // INIT Functions;

        void Awake()
        {
            orientations = new Quaternion[2]
            {
                Quaternion.AngleAxis(90f + 45f, transform.up), Quaternion.AngleAxis(-90f, transform.up)
            }; // label orientations;
        }

        public void Build()
        {
            if (pointShown)
                DrawPoint();
            if (GetComponent<ExprVarSC>() && labelShown)
            {
                DrawName();
                if (transform.parent.GetComponent<CallGC>() && transform.parent.GetComponent<ExprListGC>().returnWP == this)
                {
                    transform.localRotation = Quaternion.identity;
                    labelText.transform.Translate(Vector3.right * 2.5f * Settings.globalScale);
                    labelText.transform.Translate(Vector3.down * 5f * Settings.globalScale);
                }
            }
        }

        public void Dstroy()
        {
            if (point)
            {
                Destroy(point.gameObject);
                point = null;
            }

            if (labelText)
            {
                Destroy(labelText.gameObject);
                labelText = null;
            }
        }

        public void DrawName()
        {
            // - add text to WP;
            labelText = Items.Items.NewText(name, false, 20, TextAnchor.MiddleLeft, true);
            labelText.transform.SetParent(transform, false);
            labelText.gameObject.SetActive(labelShown);
            OrientName(nameOrient);
        }

        public void DrawPoint()
        {
            GameObject pointGO = Instantiate(Shapes.cylinder.gameObject);
            pointGO.SetActive(true);
            point = pointGO.GetComponent<Polygon>();
            point.name = "Point";
            point.transform.localScale = new Vector3(.8f * Settings.globalScale, .1f * Settings.globalScale,
                .8f * Settings.globalScale);
            point.rend.material.color = Settings.offColor;
            point.transform.SetParent(transform, false);
        }

        // ACTION Functions;
        public void SetName(string passName)
        {
            // (re)name WP and apply name to other end of link;
            labelText.Set(passName);
        }

        public void MoveTo(Vector3 moveTo)
        {
            // Special move function so that every time WP is moved the corresponding routes and links are updated;
            transform.localPosition = moveTo;
            UpdateAllLinks();
        }

        public void MoveToPos(Vector3 moveTo)
        {
            // Special move function so that every time WP is moved the corresponding routes and links are updated;
            transform.position = moveTo;
            UpdateAllLinks();
        }

        public void UpdateAllLinks()
        {
            foreach (Link link in refLinks)
                if (link)
                    if (link.gameObject.activeInHierarchy)
                        link.UpdateLink(false);
        }

        public void Show(bool pointShow, bool labelShow)
        {
            // show/hide point;
            pointShown = pointShow;
            if (point)
                point.gameObject.SetActive(pointShown);

            // show/hide label;
            labelShown = labelShow;
            if (labelText)
                labelText.gameObject.SetActive(labelShown);
        }

        public void OrientName(int orient)
        {
            // left or right align for label text;
            nameOrient = orient;
            float pad = r - .5f * Settings.globalScale; // pad is current WP radius + 1f..;
            if (labelText)
            {
                // either right horiz or 45 ang;
                transform.localRotation = orientations[nameOrient];
                //   labelText.SetAlign(alignments[nameOrient]);
                labelText.transform.localPosition = Vector3.zero;
                labelText.transform.Translate(Vector3.right * pad);
            }
        }

        public void AutoDestroy()
        {
            StopAllCoroutines();
            if (parentMem)
                if (parentMem.escWPs.Contains(this))
                    parentMem.escWPs.Remove(this);

            Destroy(gameObject);
        }

        public void Select(bool passSelect)
        {
        }

        // ANIMATION Functions;
        public IEnumerator SetState(int passState, int passCD)
        {
            //  state = passState;
            point.rend.material.color = colorList[passState];
            yield return null;
        }

        void Stater(Renderer rendL, Renderer rendR, Color tempColor, float lerp)
        {
            if (rendL.material.HasProperty("_Color"))
            {
                rendL.material.color = Color.Lerp(rendL.material.color, tempColor, lerp);
                rendR.material.color = Color.Lerp(rendR.material.color, tempColor, lerp);
            }
        }
    }
}