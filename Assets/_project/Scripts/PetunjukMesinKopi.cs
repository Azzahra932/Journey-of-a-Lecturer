using UnityEngine;
using UnityEngine.Events;

// Petunjuk di mesin kopi, khusus Level 1 (awal permainan).
//   1. Di awal Level 1, panah muncul menunjuk ke mesin kopi
//   2. MC mendekati mesin kopi: panah hilang (dan tidak muncul lagi), muncul tulisan "SPACE"
//   3. MC menjauh: tulisan SPACE hilang. Mendekat lagi: tulisan SPACE muncul lagi
//   4. Di level selain Level 1, petunjuk ini disembunyikan (dan hidup lagi kalau level aktif kembali jadi Level 1)
//
// Cara pakai:
//   1. Buat objek kosong "TitikMesinKopi" di mesin kopi, lalu seret ke slot Titik Mesin Kopi.
//   2. Buat objek panah khusus mesin kopi (jangan pakai panah yang dipakai script lain) dan seret ke slot Panah Ke Mesin.
//   3. Buat tulisan / gambar "SPACE" (teks UI atau sprite) dan seret ke slot Petunjuk Space.
//      PENTING: objek SPACE jangan dijadikan anak (child) dari objek panah, karena ikut mati saat panah dimatikan.
//   4. Pasang script ini di objek mana saja yang selalu aktif (mis. objek kosong "PetunjukMesinKopi").
//
// Kalau ada yang harus terjadi saat Space ditekan di dekat mesin kopi (mis. dialog), hubungkan ke event "Saat Space Ditekan".
public class PetunjukMesinKopi : MonoBehaviour
{
    [Header("Mesin Kopi")]
    public Transform titikMesinKopi;            // Objek kosong di mesin kopi. Kosong = posisi objek ini
    public float jarakDekat = 1.5f;             // Jarak MC ke mesin kopi supaya dianggap mendekat (lingkaran kuning terlihat di Scene saat objek ini dipilih)

    [Header("Petunjuk")]
    public GameObject panahKeMesin;             // Panah penunjuk ke mesin kopi. Tampil di awal, hilang begitu MC mendekat dan tidak muncul lagi
    public GameObject petunjukSpace;            // Tulisan / gambar "SPACE". Tampil selama MC dekat mesin kopi. Jangan jadikan anak dari panah

    [Header("Tampilan Tulisan SPACE")]
    [Tooltip("true = saat tulisan SPACE tampil, urutan gambarnya dinaikkan supaya tidak tertutup meja atau mesin kopi (Order in Layer untuk sprite / teks dunia, dan paling depan di induknya untuk UI).")]
    public bool paksaDiDepan = true;
    public int urutanDepan = 50;                // Order in Layer yang dipakai kalau Paksa Di Depan aktif (untuk sprite / teks dunia)

    [Header("Level")]
    public bool hanyaLevelTertentu = true;      // true = petunjuk hanya berfungsi di level di bawah. Level lain: semuanya disembunyikan
    public int levelBerfungsi = 1;              // Level tempat petunjuk berfungsi (dibaca dari DaftarMisi.levelAktif)

    [Header("Saat Space Ditekan (opsional)")]
    public KeyCode tombolInteraksi = KeyCode.Space;
    public UnityEvent saatSpaceDitekan;         // Dipanggil tiap Space ditekan selama MC dekat mesin kopi
    public bool akhiriSetelahSpace = false;     // true = setelah Space ditekan sekali, petunjuk berhenti dan disembunyikan

    [Header("Kalau MC Sudah Berdiri di Dekat Mesin Kopi Sejak Awal")]
    [Tooltip("true = kalau MC memulai permainan sudah di dalam lingkaran, panah tetap tampil dan tulisan SPACE belum muncul. Keduanya baru berganti setelah MC menjauh dulu, lalu mendekat lagi. false = langsung dianggap mendekat (panah tidak sempat tampil).")]
    public bool tungguMCMenjauhDulu = true;

    [Header("Diagnosis")]
    public bool logDiagnosis = true;            // Cetak status petunjuk di Console tiap statusnya berubah (matikan kalau sudah beres)

    private PlayerMovement pm;
    private bool pernahMendekat = false;        // true setelah MC pertama kali mendekat: panah tidak muncul lagi
    private bool pernahDiLuar = false;          // true setelah MC pernah berada di luar lingkaran
    private bool berakhir = false;              // true hanya kalau petunjuk diakhiri sengaja (AkhiriPetunjuk / Akhiri Setelah Space)
    private bool peringatanPanahDilaporkan = false;
    private bool laporanSpaceDicetak = false;   // Laporan keadaan tulisan SPACE dicetak sekali saja
    private string statusTerakhir = "";         // Untuk log: hanya dicetak kalau statusnya berubah

    void Start()
    {
        PisahkanSpaceDariPanah();

        if (panahKeMesin != null) panahKeMesin.SetActive(false);
        if (petunjukSpace != null) petunjukSpace.SetActive(false);

        if (panahKeMesin == null)
            Debug.LogWarning("[PetunjukMesinKopi] Slot Panah Ke Mesin masih kosong di Inspector, jadi panah tidak akan tampil.");
        if (petunjukSpace == null)
            Debug.LogWarning("[PetunjukMesinKopi] Slot Petunjuk Space masih kosong di Inspector, jadi tulisan SPACE tidak akan tampil.");
        if (titikMesinKopi == null)
            Debug.LogWarning("[PetunjukMesinKopi] Slot Titik Mesin Kopi kosong, jadi posisi objek script ini yang dipakai sebagai titik mesin kopi.");

        Lapor("mulai", "Script aktif di objek '" + gameObject.name + "'. Level aktif sekarang=" + DaftarMisi.levelAktif
            + ", petunjuk untuk level " + levelBerfungsi
            + ". Panah di slot = '" + ((panahKeMesin != null) ? panahKeMesin.name : "KOSONG")
            + "', tulisan SPACE di slot = '" + ((petunjukSpace != null) ? petunjukSpace.name : "KOSONG") + "'.");
    }

    // Kalau objek SPACE adalah anak dari objek panah, SPACE ikut mati saat panah dimatikan (walau sudah dinyalakan script).
    // Jadi SPACE dipindahkan keluar dari panah (posisi dan ukuran di layar tetap sama)
    private void PisahkanSpaceDariPanah()
    {
        if (panahKeMesin == null || petunjukSpace == null) return;

        if (panahKeMesin == petunjukSpace)
        {
            Debug.LogWarning("[PetunjukMesinKopi] Slot Panah Ke Mesin dan Petunjuk Space berisi objek yang SAMA ('" + panahKeMesin.name
                + "'). Isi dengan dua objek yang berbeda.");
            return;
        }

        if (petunjukSpace.transform.IsChildOf(panahKeMesin.transform))
        {
            petunjukSpace.transform.SetParent(panahKeMesin.transform.parent, true);
            Debug.LogWarning("[PetunjukMesinKopi] Objek SPACE '" + petunjukSpace.name + "' ternyata anak dari panah '" + panahKeMesin.name
                + "', jadi ikut mati saat panah dimatikan. Objek SPACE sudah dipindah keluar dari panah. "
                + "Supaya permanen, pindahkan juga di Hierarchy (seret SPACE keluar dari panah).");
        }
    }

    // Lingkaran kuning di tab Scene (saat objek ini dipilih): area MC dianggap dekat mesin kopi
    void OnDrawGizmosSelected()
    {
        Transform acuan = (titikMesinKopi != null) ? titikMesinKopi : transform;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(acuan.position, jarakDekat);
    }

    // Menghentikan petunjuk SELAMANYA dan menyembunyikan panah serta tulisan. Bisa juga dihubungkan ke event lain
    // (mis. "Saat Tugas Pertama Selesai" di LaptopInteraction) supaya petunjuk tidak tertinggal.
    public void AkhiriPetunjuk()
    {
        berakhir = true;
        SembunyikanPetunjuk();
        Lapor("berakhir", "Petunjuk diakhiri (AkhiriPetunjuk dipanggil atau Akhiri Setelah Space aktif).");
    }

    // Hanya menyembunyikan, tidak mematikan petunjuk permanen
    private void SembunyikanPetunjuk()
    {
        if (panahKeMesin != null && panahKeMesin.activeSelf) panahKeMesin.SetActive(false);
        if (petunjukSpace != null && petunjukSpace.activeSelf) petunjukSpace.SetActive(false);
    }

    private bool LevelSalah()
    {
        return hanyaLevelTertentu && DaftarMisi.levelAktif != levelBerfungsi;
    }

    void Update()
    {
        if (berakhir) return;

        // Di luar level yang ditentukan, petunjuk disembunyikan. Begitu level aktif cocok lagi, petunjuk hidup kembali
        if (LevelSalah())
        {
            SembunyikanPetunjuk();
            Lapor("level-salah", "Level aktif=" + DaftarMisi.levelAktif + ", petunjuk hanya untuk level " + levelBerfungsi
                + ". Petunjuk disembunyikan (centang Hanya Level Tertentu dimatikan kalau mau tes di level lain).");
            return;
        }

        if (pm == null) pm = FindFirstObjectByType<PlayerMovement>();
        if (pm == null)
        {
            Lapor("pm-kosong", "PlayerMovement tidak ditemukan di Scene, petunjuk menunggu.");
            return;
        }

        Transform acuan = (titikMesinKopi != null) ? titikMesinKopi : transform;
        float jarak = Vector2.Distance(acuan.position, pm.transform.position);
        bool dalamLingkaran = jarak <= jarakDekat;

        if (!dalamLingkaran) pernahDiLuar = true;

        // MC yang memulai permainan sudah di dalam lingkaran baru dianggap "mendekat" setelah menjauh dulu (kalau opsinya aktif)
        bool dekat = dalamLingkaran && (pernahDiLuar || !tungguMCMenjauhDulu);

        if (dekat) pernahMendekat = true;

        // Panah: tampil sejak awal sampai MC pertama kali mendekat, setelah itu tidak muncul lagi
        SetAktif(panahKeMesin, !pernahMendekat);

        // Tulisan SPACE: tampil selama MC dekat mesin kopi
        bool spaceBaruMenyala = dekat && petunjukSpace != null && !petunjukSpace.activeSelf;
        SetAktif(petunjukSpace, dekat);

        if (spaceBaruMenyala) TampilkanSpaceDiDepan();

        if (!pernahMendekat)
        {
            Lapor("panah", "Petunjuk jalan. Panah tampil, jarak MC ke titik mesin kopi=" + jarak.ToString("0.0") + " (Jarak Dekat=" + jarakDekat.ToString("0.0")
                + ")" + (dalamLingkaran && tungguMCMenjauhDulu ? ". MC sudah di dalam lingkaran sejak awal: menjauh dulu lalu mendekat lagi." : "."));
        }
        else
        {
            Lapor(dekat ? "space" : "jauh", dekat ? "MC dekat mesin kopi, tulisan SPACE dinyalakan." : "MC menjauh dari mesin kopi, tulisan SPACE disembunyikan.");
        }

        if (dekat && Input.GetKeyDown(tombolInteraksi))
        {
            saatSpaceDitekan.Invoke();

            if (akhiriSetelahSpace) AkhiriPetunjuk();
        }
    }

    // Dipanggil sesaat setelah tulisan SPACE dinyalakan: naikkan urutan gambarnya dan laporkan keadaannya
    private void TampilkanSpaceDiDepan()
    {
        if (petunjukSpace == null) return;

        if (paksaDiDepan)
        {
            // UI: paling depan di induknya. Sprite / teks dunia: Order in Layer dinaikkan
            petunjukSpace.transform.SetAsLastSibling();

            foreach (Renderer r in petunjukSpace.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sortingOrder < urutanDepan) r.sortingOrder = urutanDepan;
            }
        }

        if (!logDiagnosis || laporanSpaceDicetak) return;
        laporanSpaceDicetak = true;

        // Induk pertama yang nonaktif (kalau ada)
        string indukMati = "tidak ada";
        if (!petunjukSpace.activeInHierarchy)
        {
            Transform t = petunjukSpace.transform.parent;
            while (t != null && t.gameObject.activeSelf) t = t.parent;
            indukMati = (t != null) ? t.name : "tidak diketahui";
        }

        Canvas canvas = petunjukSpace.GetComponentInParent<Canvas>();
        Renderer rend = petunjukSpace.GetComponentInChildren<Renderer>(true);

        string info = "[PetunjukMesinKopi] Laporan tulisan SPACE '" + petunjukSpace.name + "': ";
        info += "aktif di Hierarchy=" + petunjukSpace.activeInHierarchy;
        info += ", induk nonaktif=" + indukMati;
        info += ", Canvas=" + ((canvas != null) ? canvas.name + " (" + canvas.renderMode + ")" : "tidak ada (berarti sprite / teks dunia)");
        info += ", Renderer=" + ((rend != null) ? rend.GetType().Name + " (terlihat kamera=" + rend.isVisible + ", Order in Layer=" + rend.sortingOrder + ")" : "tidak ada");
        info += ", posisi=" + petunjukSpace.transform.position;
        Debug.Log(info);

        if (!petunjukSpace.activeInHierarchy)
            Debug.LogWarning("[PetunjukMesinKopi] Tulisan SPACE sudah dinyalakan tapi TIDAK tampil karena induknya nonaktif: '" + indukMati
                + "'. Pindahkan objek SPACE keluar dari induk itu, atau aktifkan induknya.");
    }

    // LateUpdate jalan setelah semua Update: kalau skrip lain menyalakan panah ini lagi padahal seharusnya sudah hilang,
    // panah langsung dimatikan lagi sebelum sempat terlihat
    void LateUpdate()
    {
        if (panahKeMesin == null || !panahKeMesin.activeSelf) return;

        bool seharusnyaMati = berakhir || LevelSalah() || pernahMendekat;
        if (!seharusnyaMati) return;

        panahKeMesin.SetActive(false);

        if (!peringatanPanahDilaporkan)
        {
            peringatanPanahDilaporkan = true;
            Debug.LogWarning("[PetunjukMesinKopi] Panah '" + panahKeMesin.name + "' dinyalakan oleh skrip lain padahal seharusnya sudah hilang. "
                + "Panah dimatikan lagi. Cari skrip yang memegang panah ini (mis. skrip tutorial atau skrip level 1) dan pakai panah khusus untuk mesin kopi.");
        }
    }

    private void SetAktif(GameObject o, bool aktif)
    {
        if (o != null && o.activeSelf != aktif) o.SetActive(aktif);
    }

    // Cetak log hanya kalau statusnya berubah, supaya Console tidak penuh
    private void Lapor(string status, string pesan)
    {
        if (!logDiagnosis || statusTerakhir == status) return;

        statusTerakhir = status;
        Debug.Log("[PetunjukMesinKopi] " + pesan);
    }
}