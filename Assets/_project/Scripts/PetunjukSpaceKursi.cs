using System.Collections.Generic;
using UnityEngine;

// Tulisan "SPACE" di semua kursi pemain.
//   1. MC mendekati kursi mana pun: tulisan SPACE muncul di kursi terdekat
//   2. MC menjauh: tulisan SPACE hilang. Mendekat lagi: muncul lagi
//   3. Begitu MC duduk (di kursi mana pun), tulisan SPACE disembunyikan
//   4. Selama adegan berjalan (MC dikunci) atau game dijeda, tulisan SPACE disembunyikan
//
// Kursi dicari otomatis: semua objek yang memakai KursiPerpusInteraction, InteractiveDesk, atau KursiRektorInteraction.
// Kursi lain yang tidak memakai komponen itu bisa dimasukkan lewat slot Kursi Tambahan.
//
// Cara pakai:
//   1. Buat SATU objek tulisan / gambar "SPACE" (sprite, teks dunia, atau teks UI di Canvas Overlay), lalu seret ke slot Petunjuk Space.
//      Pakai objek SPACE khusus untuk script ini (jangan pakai yang dipakai PetunjukMesinKopi), dan jangan jadikan anak dari kursi atau panah.
//   2. Pasang script ini di objek mana saja yang selalu aktif (mis. objek kosong "PetunjukSpaceKursi").
//   3. Atur Offset Dunia supaya tulisan muncul di atas kursi (atau Offset Layar kalau SPACE berupa teks UI).
public class PetunjukSpaceKursi : MonoBehaviour
{
    [Header("Tulisan SPACE")]
    public GameObject petunjukSpace;            // Satu objek SPACE yang dipindahkan ke kursi terdekat
    public Vector3 offsetDunia = new Vector3(0f, 0.8f, 0f);   // Jarak tulisan dari pusat kursi (untuk sprite / teks dunia)
    public Vector2 offsetLayar = new Vector2(0f, 60f);        // Jarak tulisan dari kursi dalam piksel (kalau SPACE berupa teks UI di Canvas Overlay)
    [Tooltip("true = saat tulisan SPACE tampil, urutan gambarnya dinaikkan supaya tidak tertutup meja atau kursi.")]
    public bool paksaDiDepan = true;
    public int urutanDepan = 50;                // Order in Layer yang dipakai kalau Paksa Di Depan aktif (untuk sprite / teks dunia)

    [Header("Kursi")]
    public float jarakDekat = 1.2f;             // Jarak MC ke kursi supaya tulisan muncul (lingkaran kuning terlihat di Scene saat objek ini dipilih)
    [Tooltip("Kursi lain yang tidak memakai KursiPerpusInteraction, InteractiveDesk, atau KursiRektorInteraction. Opsional.")]
    public Transform[] kursiTambahan;
    [Tooltip("Selang (detik) mencari ulang kursi di Scene, kalau ada kursi yang baru diaktifkan. 0 = hanya dicari sekali di awal.")]
    public float selangMuatUlang = 3f;

    [Header("Kapan Tulisan Disembunyikan")]
    public bool sembunyiSaatDuduk = true;               // true = tulisan hilang selama MC duduk di kursi mana pun
    public bool sembunyiSaatPemainTerkunci = true;      // true = tulisan hilang selama MC dikunci (mis. saat adegan atau dialog)
    public bool sembunyiSaatWaktuBerhenti = true;       // true = tulisan hilang selama game dijeda (Time.timeScale = 0)

    [Header("Level")]
    public bool hanyaLevelTertentu = false;             // true = hanya berfungsi di level yang terdaftar di bawah
    public int[] levelBerfungsi = new int[] { 1, 2, 3, 4, 5 };   // Dibaca dari DaftarMisi.levelAktif

    [Header("Diagnosis")]
    public bool logDiagnosis = true;            // Cetak jumlah kursi dan kursi yang dipakai di Console (matikan kalau sudah beres)

    private readonly List<Behaviour> daftarKursi = new List<Behaviour>();
    private PlayerMovement pm;
    private float waktuMuatUlang = 0f;
    private bool peringatanSpaceKosong = false;
    private bool peringatanTanpaKursi = false;
    private string kursiTerakhirDilaporkan = "";

    void Start()
    {
        if (petunjukSpace != null) petunjukSpace.SetActive(false);

        MuatKursi();

        if (petunjukSpace == null)
            Debug.LogWarning("[PetunjukSpaceKursi] Slot Petunjuk Space masih kosong di Inspector, jadi tulisan SPACE tidak akan tampil.");
    }

    // Lingkaran kuning di tab Scene (saat objek ini dipilih): area MC dianggap dekat kursi
    void OnDrawGizmosSelected()
    {
        List<Behaviour> sementara = new List<Behaviour>();
        KumpulkanKursi(sementara);

        Gizmos.color = Color.yellow;

        foreach (Behaviour b in sementara)
        {
            if (b != null) Gizmos.DrawWireSphere(b.transform.position, jarakDekat);
        }

        if (kursiTambahan != null)
        {
            foreach (Transform t in kursiTambahan)
            {
                if (t != null) Gizmos.DrawWireSphere(t.position, jarakDekat);
            }
        }
    }

    // Cari ulang semua kursi di Scene (termasuk yang nonaktif, supaya tetap terdaftar kalau nanti diaktifkan)
    private void MuatKursi()
    {
        KumpulkanKursi(daftarKursi);

        if (selangMuatUlang > 0f) waktuMuatUlang = Time.unscaledTime + selangMuatUlang;

        if (logDiagnosis)
            Debug.Log("[PetunjukSpaceKursi] Kursi ditemukan: " + daftarKursi.Count + " (komponen kursi) + "
                + ((kursiTambahan != null) ? kursiTambahan.Length : 0) + " (kursi tambahan).");
    }

    private void KumpulkanKursi(List<Behaviour> hasil)
    {
        hasil.Clear();

        foreach (KursiPerpusInteraction k in FindObjectsByType<KursiPerpusInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            hasil.Add(k);

        foreach (InteractiveDesk d in FindObjectsByType<InteractiveDesk>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            hasil.Add(d);

        foreach (KursiRektorInteraction r in FindObjectsByType<KursiRektorInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            hasil.Add(r);
    }

    // True kalau MC sedang duduk di kursi ini
    private bool KursiSedangDuduk(Behaviour b)
    {
        KursiPerpusInteraction kp = b as KursiPerpusInteraction;
        if (kp != null) return kp.sedangDuduk;

        InteractiveDesk d = b as InteractiveDesk;
        if (d != null) return d.SedangDuduk;

        KursiRektorInteraction kr = b as KursiRektorInteraction;
        if (kr != null) return kr.SedangDuduk;

        return false;
    }

    private bool LevelBoleh()
    {
        if (!hanyaLevelTertentu || levelBerfungsi == null) return true;

        foreach (int l in levelBerfungsi)
        {
            if (l == DaftarMisi.levelAktif) return true;
        }

        return false;
    }

    void Update()
    {
        if (petunjukSpace == null)
        {
            if (!peringatanSpaceKosong)
            {
                peringatanSpaceKosong = true;
                Debug.LogWarning("[PetunjukSpaceKursi] Slot Petunjuk Space kosong, tulisan SPACE tidak bisa tampil.");
            }
            return;
        }

        if (selangMuatUlang > 0f && Time.unscaledTime >= waktuMuatUlang) MuatKursi();

        if (!LevelBoleh()) { Sembunyikan(); return; }

        if (pm == null) pm = FindFirstObjectByType<PlayerMovement>();
        if (pm == null) { Sembunyikan(); return; }

        if (sembunyiSaatPemainTerkunci && !pm.enabled) { Sembunyikan(); return; }
        if (sembunyiSaatWaktuBerhenti && Time.timeScale <= 0f) { Sembunyikan(); return; }

        Vector2 posisiMC = pm.transform.position;
        Transform terdekat = null;
        float jarakTerdekat = jarakDekat;
        bool adaYangDuduk = false;

        // Kursi dari komponen kursi
        foreach (Behaviour b in daftarKursi)
        {
            if (b == null) continue;

            if (KursiSedangDuduk(b)) adaYangDuduk = true;

            // Kursi yang komponennya dimatikan (mis. sedang dikunci adegan) tidak ditunjukkan
            if (!b.isActiveAndEnabled) continue;

            float jarak = Vector2.Distance(posisiMC, b.transform.position);
            if (jarak <= jarakTerdekat)
            {
                jarakTerdekat = jarak;
                terdekat = b.transform;
            }
        }

        // Kursi tambahan
        if (kursiTambahan != null)
        {
            foreach (Transform t in kursiTambahan)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;

                float jarak = Vector2.Distance(posisiMC, t.position);
                if (jarak <= jarakTerdekat)
                {
                    jarakTerdekat = jarak;
                    terdekat = t;
                }
            }
        }

        if (daftarKursi.Count == 0 && (kursiTambahan == null || kursiTambahan.Length == 0) && !peringatanTanpaKursi)
        {
            peringatanTanpaKursi = true;
            Debug.LogWarning("[PetunjukSpaceKursi] Tidak ada kursi yang ditemukan di Scene. Isi slot Kursi Tambahan kalau kursinya tidak memakai KursiPerpusInteraction, InteractiveDesk, atau KursiRektorInteraction.");
        }

        if (sembunyiSaatDuduk && adaYangDuduk) { Sembunyikan(); return; }

        if (terdekat == null) { Sembunyikan(); return; }

        PindahkanKe(terdekat);
        Tampilkan();

        if (logDiagnosis && kursiTerakhirDilaporkan != terdekat.name)
        {
            kursiTerakhirDilaporkan = terdekat.name;
            Debug.Log("[PetunjukSpaceKursi] MC dekat kursi '" + terdekat.name + "' (jarak " + jarakTerdekat.ToString("0.0") + "), tulisan SPACE tampil.");
        }
    }

    // Menaruh tulisan SPACE di atas kursi: teks UI di Canvas Overlay lewat posisi layar, selain itu lewat posisi dunia
    private void PindahkanKe(Transform kursi)
    {
        RectTransform rt = petunjukSpace.transform as RectTransform;
        Canvas canvas = (rt != null) ? petunjukSpace.GetComponentInParent<Canvas>() : null;

        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            Camera kamera = Camera.main;
            if (kamera == null) return;

            Vector3 layar = kamera.WorldToScreenPoint(kursi.position);
            rt.position = new Vector3(layar.x + offsetLayar.x, layar.y + offsetLayar.y, 0f);
        }
        else
        {
            petunjukSpace.transform.position = kursi.position + offsetDunia;
        }
    }

    private void Tampilkan()
    {
        if (petunjukSpace.activeSelf) return;

        petunjukSpace.SetActive(true);

        if (!paksaDiDepan) return;

        // UI: paling depan di induknya. Sprite / teks dunia: Order in Layer dinaikkan
        petunjukSpace.transform.SetAsLastSibling();

        foreach (Renderer r in petunjukSpace.GetComponentsInChildren<Renderer>(true))
        {
            if (r.sortingOrder < urutanDepan) r.sortingOrder = urutanDepan;
        }
    }

    private void Sembunyikan()
    {
        if (petunjukSpace != null && petunjukSpace.activeSelf) petunjukSpace.SetActive(false);
        kursiTerakhirDilaporkan = "";
    }
}