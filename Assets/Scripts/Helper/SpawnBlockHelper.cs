using UnityEngine;
using VContainer;

public class SpawnBlockHelper : MonoBehaviour {

    [SerializeField] private GridManager gridManager;
    [SerializeField] Vector2Int spawnPosition = new Vector2Int(4, 22);

    public void SpawnBlock() {

        // Trigger the block spawn event
        gridManager.HelperSpawnBlock(spawnPosition);

    }



}
