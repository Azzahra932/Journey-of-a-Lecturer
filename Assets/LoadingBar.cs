using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoadingBar : MonoBehaviour
{
    public Slider bar;
    public string namaSceneTujuan = "MainMenu";
    public float durasiMinimal = 2f;

    IEnumerator Start()
    {
        if (bar != null) bar.value = 0f;

        AsyncOperation op = SceneManager.LoadSceneAsync(namaSceneTujuan);
        op.allowSceneActivation = false;

        float t = 0f;
        while (op.progress < 0.9f || t < durasiMinimal)
        {
            t += Time.deltaTime;
            float p = Mathf.Min(op.progress / 0.9f, t / durasiMinimal);
            if (bar != null) bar.value = p;
            yield return null;
        }

        if (bar != null) bar.value = 1f;
        yield return new WaitForSeconds(0.2f);
        op.allowSceneActivation = true;
    }
}