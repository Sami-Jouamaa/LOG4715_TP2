using TMPro;
using UnityEngine;

public class DeathCounterUI : MonoBehaviour
{
    [SerializeField] PlayerControler player;
    [SerializeField] TMP_Text label;
    [SerializeField] string format = "Deaths: {0}";

    void Awake()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        if (player == null) player = FindFirstObjectByType<PlayerControler>();
    }

    void OnEnable()
    {
        player.DeathCountChanged += Refresh;
        Refresh(player.DeathCount);   
    }

    void OnDisable()
    {
        player.DeathCountChanged -= Refresh;
    }

    void Refresh(int count)
    {
        label.text = string.Format(format, count);
    }
}