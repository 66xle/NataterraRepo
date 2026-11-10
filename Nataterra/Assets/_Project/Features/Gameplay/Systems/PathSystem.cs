using PurrNet;
using System.Collections.Generic;
using System.Threading.Tasks;
using TGS;
using UnityEngine;
using VisualPath;

public class PathSystem : NetworkBehaviour
{
    public VisualPathManager PathManager;
    public GraphManager GraphManager;
     
    TerrainGridSystem _tgs;

    GameObject _currentPathBorder;


    
    public void Setup()
    {
        _tgs = TerrainGridSystem.instance;
    }


    public void CreateCorridor(List<Vector3> borderVertices)
    {

    }

    public CellBorderData GetBorderData(List<Cell> cells)
    {
        return _tgs.CellGetBorderData(cells);
    }

    public List<VisualHex> ConvertHexes(List<Cell> tgsCells)
    {
        List<VisualHex> listHex = new();

        foreach (Cell cell in tgsCells)
        {
            int index = cell.index;
            Vector3 center = _tgs.CellGetPosition(index);

            int count = _tgs.CellGetVertexCount(index);
            Vector3[] corners = new Vector3[count];

            for (int v = 0; v < count; v++)
            {
                Vector3 worldPos = _tgs.CellGetVertexPosition(index, v);
                corners[v] = worldPos;
            }

            listHex.Add(new VisualHex(index, center, corners));
        }

        return listHex;
    }

   

    private void HighlightHexPath(List<VisualHex> corridors)
    {
        if (_currentPathBorder != null)
            Destroy(_currentPathBorder);

        List<int> cells = new();
        foreach (VisualHex hex in corridors)
        {
            cells.Add(hex.Id);
        }

        _currentPathBorder = _tgs.CellDrawBorder(cells, Color.orange);
    }
}
