using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerScore : MonoBehaviour
{
    public Text ScoreText;

    public static int Score = 0;

    private void Start()
    {
        Score = 0;
    }

    private void Update()
    {
        if (ScoreText == null)
            return;

        ScoreText.text = $"Score: {Score}";
    }
}
