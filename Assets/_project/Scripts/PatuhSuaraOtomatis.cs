using UnityEngine;

// Satu script untuk semua sound effect: semua AudioSource di Scene otomatis ikut pengaturan Suara dari menu,
// termasuk suara bar berputar di semua scene dan laptop, tanpa perlu mengubah script lain satu per satu.
//
// Cara pasang: taruh di SATU objek yang SELALU aktif (mis. objek kosong "PengaturSuara", atau objek yang memasang Popup Pengaturan).
//
// Aturan:
//  - AudioSource yang sudah punya komponen PatuhPengaturanAudio (mis. musik latar) tidak disentuh, mereka mengatur dirinya sendiri.
//  - AudioSource lain (suara bar, klik, reward, langkah, dll) dimatikan / dinyalakan sesuai pengaturan Suara.
//  - AudioSource yang dibuat otomatis saat game berjalan juga ikut, karena Scene diperiksa berkala.
public class PatuhSuaraOtomatis : MonoBehaviour
{
    [Tooltip("Jeda (detik) antar pemeriksaan untuk menangkap AudioSource yang baru dibuat saat game berjalan.")]
    public float selangPemeriksaan = 0.25f;

    [Tooltip("AudioSource yang TIDAK ikut diatur (mis. musik latar yang belum punya PatuhPengaturanAudio).")]
    public AudioSource[] dikecualikan;

    private float waktuBerikutnya = 0f;

    void OnEnable()
    {
        PengaturanAudio.OnBerubah += Terapkan;
        Terapkan();
    }

    void OnDisable()
    {
        PengaturanAudio.OnBerubah -= Terapkan;
    }

    void Update()
    {
        // Pakai waktu nyata supaya tetap jalan saat game berhenti (mis. box tutorial dengan Time.timeScale 0)
        if (Time.unscaledTime < waktuBerikutnya) return;

        waktuBerikutnya = Time.unscaledTime + Mathf.Max(0.05f, selangPemeriksaan);
        Terapkan();
    }

    private void Terapkan()
    {
        bool mati = PengaturanAudio.SuaraMati;

        foreach (AudioSource a in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (a == null) continue;
            if (a.GetComponent<PatuhPengaturanAudio>() != null) continue;
            if (dikecualikan != null && System.Array.IndexOf(dikecualikan, a) >= 0) continue;

            if (a.mute != mati) a.mute = mati;
        }
    }
}