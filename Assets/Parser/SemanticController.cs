using UnityEngine;

namespace Parser
{
    public abstract class SemanticController : MonoBehaviour
    {
        public string Original = "";
        public GraphicalController GC;

        public void ReCompile(string fromText)
        {
            //Parser miniParser = new Parser(fromText, 0);
            //miniParser.GetGenericSC(this, transform);
        }

        SymbolTable st;

        public SymbolTable ST
        {
            get => st;
            set => st = value;
        }
    }
}