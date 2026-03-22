using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    public GameObject pauseButton;
    public GameObject unpauseButton;

    private bool isPaused = false;

    private void Awake()
    {
        
    }

    private void Start()
    {
        
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !isPaused)
        {
            Pause();
        }
        else if(Input.GetKeyDown(KeyCode.Escape) && isPaused)
        {
            unPause();
        }
    }

    public void Pause()
    {
        Time.timeScale = 0f;

        isPaused = true;

        pauseButton.SetActive(false);
        unpauseButton.SetActive(true);
    }

    public void unPause()
    {
        Time.timeScale = 1f;

        isPaused = false;

        pauseButton.SetActive(true);
        unpauseButton.SetActive(false);
    }
}
