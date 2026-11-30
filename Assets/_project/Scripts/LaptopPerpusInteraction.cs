using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Level 2 - Laptop perpustakaan (menggantikan buku setelah Scene 4).
// Terbuka setelah Scene 4 selesai (dipanggil otomatis dari AdeganLevel2Scene4, atau lewat BukaAktivitasBerulang()).
// Alur: MC duduk di kursi perpustakaan -> ikon E -> tekan E -> dua box pilihan (Jujur / Curang)
//       -> bar hijau berputar (+ sound) -> poin -> reward -> energi berkurang -> cooldown (layar laptop redup + baterai).
// Setelah level 2 selesai (level aktif > levelAktivitas), laptop mati total dan tidak ikut ke level 3 dst.
//
// Kalau E ditekan dan tidak terjadi apa-apa, lihat Console: tiap E ditekan dicetak status laptop (Log Diagnosis).
// Kalau TIDAK ada log sama sekali, komponen ini sedang dimatikan (enabled = false) oleh adegan lain.
public class LaptopPerpusInteraction : MonoBehaviour
{
    [Header("Status")]
    public bool terbuka = false;                // Baru bisa dipakai setelah Scene 4 selesai
    public bool logDiagnosis = true;            // Cetak status laptop di Console tiap tombol E ditekan (matikan kalau sudah beres)

    [Header("Level")]
    public bool hanyaDiLevelTertentu = true;    // true = laptop hanya berfungsi di level di bawah. Mulai level berikutnya (3, 4, 5) mati total
    public int levelAktivitas = 2;              // Level tempat laptop berfungsi (dibaca dari DaftarMisi.levelAktif)
    public bool sembunyikanLaptopDiLevelAtas = false;   // true = gambar laptop juga dihilangkan di level berikutnya (kalau laptop tidak dipakai di level 3)

    [Header("Sembunyikan Sebelum Terbuka (Level 1)")]
    [Tooltip("Centang = laptop ini tidak terlihat dan tidak bisa menghalangi sebelum Scene 4 Level 2 selesai (jadi tidak muncul di Level 1), lalu muncul sendiri saat terbuka. Objeknya TETAP aktif di Hierarchy, jangan dimatikan manual.")]
    public bool sembunyikanSebelumTerbuka = true;
    [Tooltip("Objek tambahan yang ikut disembunyikan sebelum terbuka (mis. meja/laptop terpisah, ikon). Opsional.")]
    public GameObject[] objekDisembunyikan;

    [Header("Syarat Duduk")]
    public KursiPerpusInteraction kursiPerpus;  // MC harus duduk di kursi perpustakaan
    public KeyCode tombolInteraksi = KeyCode.E;
    [Tooltip("Jeda (detik) setelah MC duduk sebelum tombol interaksi laptop dibaca. Mencegah tombol duduk langsung membuka box pilihan.")]
    public float jedaSetelahDuduk = 0.3f;

    [Header("Ikon E")]
    public GameObject petunjukTekanE;           // Ikon E di atas laptop (boleh objek yang sama dengan Ikon E di adegan Scene 4)

    [Header("Pilihan Jujur / Curang (WAJIB diisi di komponen ini, sebaiknya duplikat terpisah dari yang ada di adegan Scene 4)")]
    public GameObject boxPilihan1;              // Box pilihan jujur
    public GameObject boxPilihan2;              // Box pilihan curang
    public Button tombolJujur;                  // Button di box jujur (jangan isi On Click di Inspector, dipasang lewat script)
    public Button tombolCurang;                 // Button di box curang (jangan isi On Click di Inspector, dipasang lewat script)
    public float durasiJujur = 10f;             // Lama bar berputar kalau jujur (detik)
    public float durasiCurang = 5f;             // Lama bar berputar kalau curang (detik)
    public float penguranganIntegritasCurang = 10f;   // Integritas berkurang kalau curang

    [Header("Bar Hijau Berputar")]
    public GameObject canvasProgressBar;        // Objek induk bar
    public Image circularProgressBar;           // Image bar (Image Type: Filled)

    [Header("Sound Effect Bar Berputar")]
    public AudioClip suaraKerja;                // File suara. Kosong = tanpa suara
    [Range(0f, 1f)] public float volumeSuaraKerja = 1f;
    public bool suaraDiulang = true;            // true = suara diulang terus selama bar berputar
    public AudioSource audioSource;             // Kosong = dibuat otomatis di objek ini

    [Header("Hasil")]
    public int jumlahPoin = 10;                 // Poin tiap selesai
    public int indexReward = 5;                 // Nomor reward di RewardManager (5 = Karya Ilmiah). -1 = tanpa reward
    public float biayaEnergi = 15f;             // Energi yang berkurang tiap selesai
    public EnergyBar energyBar;                 // Kosong = dicari otomatis

    [Header("Cooldown Baterai")]
    public float durasiCooldown = 60f;          // Jeda (detik) sebelum laptop bisa dipakai lagi
    public GameObject ikonBateraiLemah;         // Objek induk baterai, muncul saat cooldown
    public IndikatorBaterai indikatorBaterai;   // Script pengisi segmen baterai
    public TMP_Text teksCooldown;               // Teks di dekat baterai (contoh "Recharging...")
    public string isiTeksCooldown = "Recharging...";
    public GameObject teksIstirahat;            // Opsional: teks "Laptop sedang istirahat" saat E ditekan selama cooldown
    public float lamaTeksIstirahat = 1.5f;
    public SpriteRenderer spriteLaptop;         // Kosong = ambil dari objek ini
    public Color warnaNormal = Color.white;
    public Color warnaCooldown = new Color(0.45f, 0.45f, 0.45f, 1f);   // Layar redup

    private bool sedangBekerja = false;
    private bool sedangTampil = true;
    private bool cooldownAktif = false;
    private bool cooldownDibatalkan = false;    // True kalau ResetCooldown dipanggil saat aktivitas masih berjalan: cooldown tidak dimulai setelahnya
    private float cooldownSelesaiPada = 0f;
    private float teksSembunyiPada = 0f;
    private float waktuTerbuka = 0f;
    private bool dudukSebelumnya = false;
    private float waktuMulaiDuduk = 0f;
    private int pilihan = 0;                    // 0 = belum memilih, 1 = jujur, 2 = curang
    private bool dibersihkanSekali = false;     // Pembersihan level atas baru dilakukan sekali

    public bool SedangSibuk { get { return sedangBekerja; } }

    // Level setelah level aktivitas (3, 4, 5): laptop tidak berfungsi lagi
    private bool LevelSudahLewat()
    {
        return hanyaDiLevelTertentu && DaftarMisi.levelAktif > levelAktivitas;
    }

    void Start()
    {
        if (petunjukTekanE != null) petunjukTekanE.SetActive(false);
        if (boxPilihan1 != null) boxPilihan1.SetActive(false);
        if (boxPilihan2 != null) boxPilihan2.SetActive(false);
        if (canvasProgressBar != null) canvasProgressBar.SetActive(false);
        if (ikonBateraiLemah != null) ikonBateraiLemah.SetActive(false);
        if (teksCooldown != null) teksCooldown.gameObject.SetActive(false);
        if (teksIstirahat != null) teksIstirahat.SetActive(false);

        if (spriteLaptop == null) spriteLaptop = GetComponent<SpriteRenderer>();
        if (spriteLaptop != null) spriteLaptop.color = warnaNormal;

        // Level 1: laptop belum ada. Terlihat lagi setelah terbuka (Scene 4 Level 2 selesai)
        AturTampilan(terbuka || !sembunyikanSebelumTerbuka);

        if (energyBar == null) energyBar = FindFirstObjectByType<EnergyBar>();

        if (tombolJujur != null) tombolJujur.onClick.AddListener(PilihJujur);
        if (tombolCurang != null) tombolCurang.onClick.AddListener(PilihCurang);
    }

    // Kalau komponen ini sempat dimatikan lalu dinyalakan lagi (mis. oleh adegan lain) saat Alur() sedang jalan,
    // coroutine-nya ikut mati dan sedangBekerja bisa tertinggal true selamanya. Di sini keadaannya dipulihkan.
    void OnEnable()
    {
        if (sedangBekerja)
        {
            Debug.LogWarning("[LaptopPerpus] Aktivitas sebelumnya terputus (komponen sempat dimatikan). Status dipulihkan supaya laptop bisa dipakai lagi.");
            sedangBekerja = false;
            pilihan = 0;
            if (kursiPerpus != null) kursiPerpus.TerkunciEksternal = false;
            if (boxPilihan1 != null) boxPilihan1.SetActive(false);
            if (boxPilihan2 != null) boxPilihan2.SetActive(false);
            if (canvasProgressBar != null) canvasProgressBar.SetActive(false);

            // Aktivitas yang terputus dianggap belum selesai, jadi tidak ada cooldown tersisa dari sebelumnya
            if (!cooldownAktif)
            {
                cooldownSelesaiPada = 0f;
                if (spriteLaptop != null) spriteLaptop.color = warnaNormal;
            }
        }
    }

    void OnDisable()
    {
        HentikanSuaraKerja();
    }

    void OnDestroy()
    {
        if (tombolJujur != null) tombolJujur.onClick.RemoveListener(PilihJujur);
        if (tombolCurang != null) tombolCurang.onClick.RemoveListener(PilihCurang);
    }

    // ---------- Sound effect bar berputar ----------
    private void MulaiSuaraKerja()
    {
        if (suaraKerja == null) return;
        if (PengaturanAudio.SuaraMati) return;   // ikut pengaturan suara dari menu

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;   // suara 2D: sama keras di mana pun posisi kamera
        }

        audioSource.clip = suaraKerja;
        audioSource.loop = suaraDiulang;
        audioSource.volume = volumeSuaraKerja;
        audioSource.Play();
    }

    private void HentikanSuaraKerja()
    {
        if (audioSource != null && audioSource.isPlaying && audioSource.clip == suaraKerja)
            audioSource.Stop();
    }

    // Tampilkan atau sembunyikan laptop (gambar, collider, dan objek tambahan) tanpa menonaktifkan objek ini
    private void AturTampilan(bool tampil)
    {
        sedangTampil = tampil;
        if (spriteLaptop != null) spriteLaptop.enabled = tampil;

        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = tampil;

        if (objekDisembunyikan != null)
        {
            foreach (GameObject o in objekDisembunyikan)
            {
                if (o != null) o.SetActive(tampil);
            }
        }
    }

    // Menyalakan box pilihan dan memastikan terlihat: semua parent dipaksa aktif, lalu box dipindah ke urutan paling atas di Canvas
    private void NyalakanBox(GameObject box)
    {
        if (box == null) return;

        Transform t = box.transform.parent;
        while (t != null)
        {
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            t = t.parent;
        }

        box.SetActive(true);
        box.transform.SetAsLastSibling();   // tampil paling atas, tidak tertutup box atau overlay lain
    }

    // Hanya memunculkan laptop (gambar dan collider), aktivitas berulang BELUM terbuka.
    // Dipanggil saat laptop harus terlihat tapi belum dipakai, mis. selama Scene 4 atau saat masuk Level 2.
    public void TampilkanLaptop()
    {
        if (LevelSudahLewat()) return;
        AturTampilan(true);
    }

    // Dipanggil setelah Scene 4 selesai kalau laptop baru saja dipakai di adegan:
    // aktivitas berulang terbuka, tapi laptop langsung cooldown (layar redup + baterai terisi bertahap)
    public void BukaDenganCooldown()
    {
        BukaAktivitasBerulang();
        MulaiCooldown();
    }

    // Dipanggil setelah Scene 4 selesai
    public void BukaAktivitasBerulang()
    {
        if (LevelSudahLewat()) return;

        AturTampilan(true);
        terbuka = true;
        waktuTerbuka = Time.time;
        cooldownSelesaiPada = 0f;
        Debug.Log("[LaptopPerpus] Aktivitas karya ilmiah terbuka untuk dikerjakan berulang.");
    }

    // Boleh dipanggil dari event "Saat Masuk Level 3" (tidak wajib lagi, karena laptop sudah mati otomatis di level 3 ke atas).
    // Cooldown (baterai mengisi) diputus dan laptop siap dipakai dari keadaan penuh.
    public void ResetCooldown()
    {
        // Aktivitas sedang berjalan: biarkan selesai, tapi cooldown tidak dimulai setelahnya
        if (sedangBekerja)
        {
            cooldownDibatalkan = true;
            return;
        }

        BersihkanCooldown();
        Debug.Log("[LaptopPerpus] Cooldown diputus, laptop perpustakaan siap dipakai.");
    }

    private void BersihkanCooldown()
    {
        cooldownAktif = false;
        cooldownSelesaiPada = 0f;

        if (ikonBateraiLemah != null) ikonBateraiLemah.SetActive(false);
        if (teksCooldown != null) teksCooldown.gameObject.SetActive(false);
        if (teksIstirahat != null) teksIstirahat.SetActive(false);
        if (spriteLaptop != null) spriteLaptop.color = warnaNormal;
    }

    public void PilihJujur()
    {
        if (pilihan == 0) pilihan = 1;
    }

    public void PilihCurang()
    {
        if (pilihan == 0) pilihan = 2;
    }

    void Update()
    {
        // Level 3 ke atas: laptop mati total (ikon, baterai, dan cooldown dibersihkan, E tidak dibaca lagi)
        if (LevelSudahLewat())
        {
            // Aktivitas sedang berjalan (jarang terjadi): dibiarkan selesai dulu, dibersihkan sesudahnya
            if (sedangBekerja) return;

            if (!dibersihkanSekali)
            {
                dibersihkanSekali = true;
                if (petunjukTekanE != null) petunjukTekanE.SetActive(false);
                BersihkanCooldown();
                if (sembunyikanLaptopDiLevelAtas) AturTampilan(false);
                Debug.Log("[LaptopPerpus] Level " + DaftarMisi.levelAktif + ": aktivitas laptop Level 2 dimatikan.");
            }
            return;
        }
        dibersihkanSekali = false;

        // Diagnosis: status laptop tiap kali E ditekan (kalau tidak ada log sama sekali, komponen ini sedang dimatikan adegan lain)
        if (logDiagnosis && Input.GetKeyDown(tombolInteraksi))
        {
            bool dudukLog = (kursiPerpus == null) || kursiPerpus.sedangDuduk;
            Debug.Log("[LaptopPerpus] E ditekan. terbuka=" + terbuka
                + ", sedangBekerja=" + sedangBekerja
                + ", duduk=" + dudukLog + (kursiPerpus == null ? " (slot Kursi Perpus kosong)" : "")
                + ", sisaCooldown=" + Mathf.Max(0f, cooldownSelesaiPada - Time.time).ToString("0.0") + " detik"
                + ", timeScale=" + Time.timeScale
                + ", boxPilihan=" + ((boxPilihan1 != null && boxPilihan2 != null) ? "terisi" : "KOSONG")
                + ", tombolJujur/Curang=" + ((tombolJujur != null && tombolCurang != null) ? "terisi" : "KOSONG"));
        }

        // Terbuka dicentang kapan pun (termasuk saat Play di Inspector): laptop ikut muncul
        if (terbuka && !sedangTampil) AturTampilan(true);

        // Teks "istirahat" hilang otomatis
        if (teksIstirahat != null && teksIstirahat.activeSelf && Time.time >= teksSembunyiPada)
            teksIstirahat.SetActive(false);

        // Tampilan cooldown: baterai terisi bertahap
        if (cooldownAktif)
        {
            float sisa = Mathf.Max(0f, cooldownSelesaiPada - Time.time);

            if (indikatorBaterai != null && durasiCooldown > 0f)
                indikatorBaterai.SetProgress(1f - (sisa / durasiCooldown));

            if (Time.time >= cooldownSelesaiPada) SelesaiCooldown();
        }

        if (!terbuka || sedangBekerja)
        {
            // Sebelum terbuka, ikon E dikelola adegan Scene 4 (boleh objek yang sama), jadi tidak disentuh di sini.
            // Ikon hanya dimatikan selama laptop sedang dipakai.
            if (sedangBekerja && petunjukTekanE != null) petunjukTekanE.SetActive(false);
            return;
        }

        bool duduk = (kursiPerpus == null) || kursiPerpus.sedangDuduk;
        if (duduk && !dudukSebelumnya) waktuMulaiDuduk = Time.time;
        dudukSebelumnya = duduk;

        bool bolehTekanE = Time.time - waktuTerbuka >= 0.5f   // cegah tombol E dari adegan sebelumnya terbaca lagi
                           && Time.time - waktuMulaiDuduk >= jedaSetelahDuduk;   // cegah tombol duduk langsung terbaca sebagai tombol laptop

        // Selama cooldown, E tidak membuka pilihan
        if (Time.time < cooldownSelesaiPada)
        {
            if (petunjukTekanE != null) petunjukTekanE.SetActive(false);

            if (duduk && bolehTekanE && Input.GetKeyDown(tombolInteraksi))
            {
                if (teksIstirahat != null)
                {
                    teksIstirahat.SetActive(true);
                    teksSembunyiPada = Time.time + lamaTeksIstirahat;
                }
                else if (logDiagnosis)
                {
                    Debug.Log("[LaptopPerpus] Laptop masih cooldown (" + Mathf.Max(0f, cooldownSelesaiPada - Time.time).ToString("0") + " detik lagi), E belum membuka pilihan. Slot Teks Istirahat kosong, jadi tidak ada teks yang tampil.");
                }
            }
            return;
        }

        if (petunjukTekanE != null) petunjukTekanE.SetActive(duduk);

        if (duduk && bolehTekanE && Input.GetKeyDown(tombolInteraksi))
            StartCoroutine(Alur());
    }

    private IEnumerator Alur()
    {
        Debug.Log("[LaptopPerpus] Alur DIMULAI. timeScale=" + Time.timeScale);

        sedangBekerja = true;
        cooldownDibatalkan = false;
        if (petunjukTekanE != null) petunjukTekanE.SetActive(false);

        // MC tidak bisa berdiri selama aktivitas berjalan
        if (kursiPerpus != null) kursiPerpus.TerkunciEksternal = true;

        // 1. Dua box pilihan (jujur / curang)
        pilihan = 0;

        if (boxPilihan1 == null && boxPilihan2 == null)
        {
            // Box pilihan belum diisi di komponen ini: jangan macet menunggu pilihan yang tidak akan pernah datang
            Debug.LogWarning("[LaptopPerpus] Box Pilihan 1 / 2 belum diisi di komponen LaptopPerpusInteraction (ini terpisah dari box di adegan Scene 4). Seret box jujur dan box curang ke slot itu. Sementara ini dianggap memilih jujur.");
            pilihan = 1;
        }
        else
        {
            if (tombolJujur == null || tombolCurang == null)
                Debug.LogWarning("[LaptopPerpus] Tombol Jujur / Tombol Curang belum diisi di komponen LaptopPerpusInteraction, jadi klik di box tidak akan terbaca. Seret Button di dalam box ke slot itu.");

            NyalakanBox(boxPilihan1);
            NyalakanBox(boxPilihan2);
            Debug.Log("[LaptopPerpus] Box pilihan dinyalakan. box1 aktif=" + (boxPilihan1 != null && boxPilihan1.activeInHierarchy)
                + ", box2 aktif=" + (boxPilihan2 != null && boxPilihan2.activeInHierarchy));

            while (pilihan == 0) yield return null;

            if (boxPilihan1 != null) boxPilihan1.SetActive(false);
            if (boxPilihan2 != null) boxPilihan2.SetActive(false);
        }

        float durasi = durasiJujur;

        if (pilihan == 2)
        {
            durasi = durasiCurang;

            if (IntegritasManager.Instance != null)
                IntegritasManager.Instance.ReduceIntegritas(penguranganIntegritasCurang);
            else
                Debug.LogWarning("[LaptopPerpus] IntegritasManager.Instance tidak ditemukan di Scene!");
        }

        // 2. Bar hijau berputar
        if (canvasProgressBar != null) canvasProgressBar.SetActive(true);
        if (circularProgressBar != null) circularProgressBar.fillAmount = 0f;

        // Suara mulai bersamaan dengan bar berputar
        MulaiSuaraKerja();

        float timer = 0f;
        while (timer < durasi)
        {
            timer += Time.deltaTime;
            if (circularProgressBar != null) circularProgressBar.fillAmount = timer / durasi;
            yield return null;
        }

        // Suara berhenti saat bar penuh
        HentikanSuaraKerja();

        if (circularProgressBar != null) circularProgressBar.fillAmount = 1f;
        yield return new WaitForSeconds(0.3f);
        if (canvasProgressBar != null) canvasProgressBar.SetActive(false);

        // 3. Poin
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(jumlahPoin);
            Debug.Log("[LaptopPerpus] Karya ilmiah selesai! Skor bertambah +" + jumlahPoin);
        }
        else
        {
            Debug.LogWarning("[LaptopPerpus] ScoreManager.Instance tidak ditemukan di Scene!");
        }

        // 4. Reward muncul sendiri, lalu hilang sendiri
        if (indexReward >= 0 && RewardManager.Instance != null)
        {
            yield return StartCoroutine(RewardManager.Instance.RewardRoutine(indexReward));
        }

        // 5. Energi berkurang, lalu cek apakah habis
        if (energyBar != null)
        {
            energyBar.DecreaseEnergy(biayaEnergi);
            energyBar.CekEnergiHabis();
        }

        // 6. Cooldown: layar laptop redup + baterai. Dilewati kalau level sudah berganti saat aktivitas berjalan
        if (!cooldownDibatalkan && !LevelSudahLewat()) MulaiCooldown();
        cooldownDibatalkan = false;

        if (kursiPerpus != null) kursiPerpus.TerkunciEksternal = false;
        sedangBekerja = false;

        Debug.Log("[LaptopPerpus] Alur SELESAI. Cooldown " + durasiCooldown + " detik, setelah itu bisa diulang.");
    }

    private void MulaiCooldown()
    {
        cooldownSelesaiPada = Time.time + durasiCooldown;
        cooldownAktif = true;

        if (indikatorBaterai != null) indikatorBaterai.SetProgress(0f);
        if (ikonBateraiLemah != null) ikonBateraiLemah.SetActive(true);

        if (teksCooldown != null)
        {
            teksCooldown.text = isiTeksCooldown;
            teksCooldown.gameObject.SetActive(true);
        }

        if (spriteLaptop != null) spriteLaptop.color = warnaCooldown;
    }

    private void SelesaiCooldown()
    {
        cooldownAktif = false;

        if (ikonBateraiLemah != null) ikonBateraiLemah.SetActive(false);
        if (teksCooldown != null) teksCooldown.gameObject.SetActive(false);
        if (spriteLaptop != null) spriteLaptop.color = warnaNormal;
    }
}