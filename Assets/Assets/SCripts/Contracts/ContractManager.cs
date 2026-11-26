using UnityEngine;

public class ContractManager : MonoBehaviour
{
    [SerializeField] GameObject contractPrefab;
    [SerializeField] GameObject contractSpot1;
    [SerializeField] GameObject contractSpot2;
    [SerializeField] GameObject contractSpot3;

    [Header("Random Contract Generation (values are 1-100)")]
    [SerializeField, Range(1, 5)] int minSegments = 1;
    [SerializeField, Range(1, 5)] int maxSegments = 3;
    [SerializeField, Range(1, 100)] int minAmp = 5;
    [SerializeField, Range(1, 100)] int maxAmp = 60;
    [SerializeField, Range(1, 100)] int minFreq = 5;
    [SerializeField, Range(1, 100)] int maxFreq = 60;
    [SerializeField, Range(1, 100)] int margins = 5;

    private GameObject[] spawnedContracts = new GameObject[3];
    public ContractClass contract;

    RectTransform scaleCheckRef;

    private void Start()
    {
        scaleCheckRef = GameObject.Find("Cycle").GetComponent<RectTransform>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.K))
        {
            SpawnContract();
        }
    }

    /// <summary>
    /// Spawns a new contract into every currently empty spot.
    /// </summary>
    public void FillEmptySpots()
    {
        // Each successful spawn claims a slot, so this ends once every spot is taken
        // (or a spot is missing a reference / the prefab is broken).
        while (SpawnContract()) { }
    }

    /// <summary>
    /// Spawns one contract into the first free spot.
    /// Returns true if a contract was spawned, false if nothing could be spawned.
    /// </summary>
    private bool SpawnContract()
    {
        // Find the first free spot
        int slotIndex = -1;
        for (int i = 0; i < spawnedContracts.Length; i++)
        {
            if (spawnedContracts[i] == null)
            {
                slotIndex = i;
                break;
            }
        }

        if (slotIndex == -1)
            return false;

        RectTransform spotRT = GetSpotRect(slotIndex + 1);
        if (spotRT == null) return false;

        GameObject instance = Instantiate(contractPrefab, transform);
        instance.transform.localScale = scaleCheckRef.localScale;

        ContractClass contractClass = instance.GetComponentInChildren<ContractClass>();
        if (contractClass == null)
        {
            Debug.LogError("Contract prefab has no ContractClass in its hierarchy.", this);
            Destroy(instance);
            return false;
        }

        // Link the contract back to this manager and its spot
        contractClass.manager = this;
        contractClass.spotNumber = slotIndex + 1;

        // Generate the segments, then build them
        int segmentCount = Random.Range(minSegments, Mathf.Max(minSegments, maxSegments) + 1);
        for (int i = 0; i < segmentCount; i++)
        {
            int amp = Random.Range(minAmp, Mathf.Max(minAmp, maxAmp) + 1);
            int freq = Random.Range(minFreq, Mathf.Max(minFreq, maxFreq) + 1);
            contractClass.AddContractSegment(margins, amp, freq);
        }
        contractClass.BuildContractBody();

        // Claim the slot, then place the contract on it
        spawnedContracts[slotIndex] = instance;
        PlaceOnSpot(instance, contractClass, spotRT);
        return true;
    }

    /// <summary>
    /// Aligns the left edge of the contract's visible bounds to the left edge of the spot,
    /// vertically centers it, and locks it to the spot.
    /// Works in world space, so it doesn't matter whether the panel is on or off screen.
    /// </summary>
    private void PlaceOnSpot(GameObject instance, ContractClass contractClass, RectTransform spotRT)
    {
        SpriteRenderer[] renderers = instance.GetComponentsInChildren<SpriteRenderer>();
        if (renderers.Length == 0) return;

        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            combined.Encapsulate(renderers[i].bounds);

        // Spot corners in world space: 0 = bottom-left, 1 = top-left
        Vector3[] corners = new Vector3[4];
        spotRT.GetWorldCorners(corners);
        float spotLeftX = corners[0].x;
        float spotCenterY = (corners[0].y + corners[1].y) * 0.5f;

        Vector3 delta = new Vector3(
            spotLeftX - combined.min.x,
            spotCenterY - combined.center.y,
            0f);

        instance.transform.position += delta;

        // Lock the contract to the spot so it moves with it and never drifts
        instance.transform.SetParent(spotRT, true);

        // Make sure ReturnToSpawn() returns to this spot position
        foreach (ContractSegment seg in contractClass.segments)
        {
            if (seg != null) seg.RecordSpawnPosition();
        }
    }

    public void ClearSpot(int spotNumber)
    {
        int index = spotNumber - 1;
        if (index < 0 || index >= spawnedContracts.Length)
        {
            Debug.LogWarning($"ClearSpot: invalid spot number {spotNumber} (expected 1-3)");
            return;
        }

        if (spawnedContracts[index] != null)
        {
            Destroy(spawnedContracts[index]);
            spawnedContracts[index] = null;
        }
    }

    private RectTransform GetSpotRect(int spotNumber)
    {
        GameObject spot = spotNumber switch
        {
            1 => contractSpot1,
            2 => contractSpot2,
            3 => contractSpot3,
            _ => null
        };
        return spot != null ? spot.GetComponent<RectTransform>() : null;
    }
}