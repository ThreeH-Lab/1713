using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Condition expression over evidence and flags: terms joined by '&amp;'.
    /// Term forms: has:id, !has:id, flag:id, !flag:id. An empty expression is always true.
    /// </summary>
    public sealed class Condition
    {
        public readonly struct Term
        {
            public readonly bool Negated;
            public readonly bool IsFlag;
            public readonly string Id;

            public Term(bool negated, bool isFlag, string id)
            {
                Negated = negated;
                IsFlag = isFlag;
                Id = id;
            }
        }

        static readonly Dictionary<string, Condition> Cache = new Dictionary<string, Condition>();

        public IReadOnlyList<Term> Terms { get; }

        Condition(List<Term> terms) { Terms = terms; }

        public static Condition Parse(string expression)
        {
            if (!TryParse(expression, out var condition, out string error)) throw new FormatException(error);
            return condition;
        }

        public static bool TryParse(string expression, out Condition condition, out string error)
        {
            condition = null;
            error = null;
            var terms = new List<Term>();
            if (!string.IsNullOrWhiteSpace(expression))
            {
                foreach (string raw in expression.Split('&'))
                {
                    string part = raw.Trim();
                    bool negated = part.StartsWith("!");
                    if (negated) part = part.Substring(1).Trim();

                    bool isFlag;
                    if (part.StartsWith("has:")) { isFlag = false; part = part.Substring(4); }
                    else if (part.StartsWith("flag:")) { isFlag = true; part = part.Substring(5); }
                    else
                    {
                        error = $"조건식 \"{expression}\"의 \"{raw.Trim()}\"을 읽을 수 없다. has:, !has:, flag:, !flag: 중 하나여야 한다.";
                        return false;
                    }

                    part = part.Trim();
                    if (part.Length == 0 || part.IndexOf(' ') >= 0)
                    {
                        error = $"조건식 \"{expression}\"의 \"{raw.Trim()}\"에 id가 없거나 빈칸이 들어 있다.";
                        return false;
                    }
                    terms.Add(new Term(negated, isFlag, part));
                }
            }
            condition = new Condition(terms);
            return true;
        }

        public bool Evaluate(GameState state)
        {
            foreach (var term in Terms)
            {
                bool present = term.IsFlag ? state.HasFlag(term.Id) : state.HasEvidence(term.Id);
                if (present == term.Negated) return false;
            }
            return true;
        }

        public static bool Evaluate(string expression, GameState state)
        {
            string key = expression ?? "";
            if (!Cache.TryGetValue(key, out var condition))
            {
                condition = Parse(key);
                Cache[key] = condition;
            }
            return condition.Evaluate(state);
        }
    }
}
