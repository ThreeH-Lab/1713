using System.Collections.Generic;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>A table on a puzzle board: a header row, rows of cells, and a line under them.</summary>
    public sealed class TableView : MonoBehaviour
    {
        [SerializeField] GridLayoutGroup grid;
        [SerializeField] TMP_Text headerTemplate;
        [SerializeField] TMP_Text cellTemplate;
        [SerializeField] TMP_Text footer;
        /// <summary>Width shared by all columns.</summary>
        [SerializeField] float width = 880f;
        [SerializeField] float rowHeight = 52f;

        readonly List<GameObject> spawned = new List<GameObject>();
        readonly List<string> cells = new List<string>();

        public bool IsVisible => gameObject.activeSelf;
        public int ColumnCount => grid.constraintCount;
        /// <summary>Every cell as shown, header first, row by row.</summary>
        public IReadOnlyList<string> Cells => cells;
        public string Footer => footer.gameObject.activeSelf ? footer.text : "";

        public void Show(TableDef table)
        {
            Clear();
            int columns = Mathf.Max(1, table.columns.Count);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.cellSize = new Vector2(width / columns, rowHeight);

            foreach (string column in table.columns) Add(headerTemplate, column);
            foreach (var row in table.rows)
                foreach (string cell in row) Add(cellTemplate, cell);

            footer.text = table.footer;
            footer.gameObject.SetActive(table.footer != "");
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        void Add(TMP_Text template, string text)
        {
            var cell = Instantiate(template, grid.transform);
            cell.gameObject.SetActive(true);
            cell.text = text;
            spawned.Add(cell.gameObject);
            cells.Add(text);
        }

        void Clear()
        {
            foreach (var go in spawned) UiUtil.Kill(go);
            spawned.Clear();
            cells.Clear();
        }
    }
}
