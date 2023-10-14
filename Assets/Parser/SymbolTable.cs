using System;
using System.Collections.Generic;

namespace Parser
{
    public class SymbolTable
    {
        //instead just make the key the name concatenated with a dot and the scope..
        SortedDictionary<string, SemanticController> table;

        HashSet<string> library =
            new()
            {
                "+",
                "-",
                "*",
                "%",
                "comp"
            };

        public SymbolTable()
        {
            table = new SortedDictionary<string, SemanticController>();
        }

        public void Put(string name, SemanticController value, string scope)
        {
            if (scope == "" && name != "main" && name != "")
                throw new NotImplementedException();
            if (value == null)
                throw new NotImplementedException();
            table.Add(scope + "." + name, value);
        }

        public SemanticController GetSC(string name, string scope)
        {
            if (scope == "" && name != "main")
                throw new NotImplementedException();
            SemanticController sc = table[scope + "." + name];
            if (sc == null)
                throw new NotImplementedException();
            return sc;
        }

        public bool Contains(string name, string scope)
        {
            if (scope == "" && name != "main")
                throw new NotImplementedException();
            //if (table.ContainsKey(scope + "." + name) && table[scope. )
            return table.ContainsKey(scope + "." + name);
        }

        public bool LibContains(string name)
        {
            return library.Contains(name);
        }

        public bool IsLocal(string name, string scope)
        {
            if (name == "comp")
                return false;
            return !(library.Contains(name) || table.ContainsKey(scope + "." + name));
        }

        public void Del(string name, string scope)
        {
            if (scope == "" && name != "main")
                throw new NotImplementedException();
            table.Remove(scope + "." + name);
        }
    }
}