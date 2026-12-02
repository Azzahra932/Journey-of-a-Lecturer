using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Level 2 - Scene 6 (Melakukan pengabdian), Lokasi: Community Center
//   1. Scene sebelumnya selesai -> SiapkanScene() dipanggil (Mitra Pengabdian muncul)
//   2. MC mendekati kursi dan menekan Space untuk duduk
//   3. PERTAMA KALI: dua box dialog (Mitra Pengabdian, lalu Pemain), Space untuk lanjut
//   4. Ikon E muncul. Tekan E: bar hijau berputar -> poin +5 -> reward -> energi berkurang -> cooldown (bar bulat)
//   5. Setelah cooldown selesai, kegiatan bisa dikerjakan lagi (tanpa dialog)
//
// Pasang script ini di objek mana saja yang selalu aktif (mis. objek kosong "AdeganPengabdian").
// Kursinya memakai komponen KursiPerpusInteraction (Space untuk duduk, W/A/S/D untuk berdiri).
public class AdeganLevel2Scene6 : MonoBehaviour
{
    [Header("Syarat Mulai")]
    public bool langsungSiap = false;           // Centang untuk tes tanpa menyelesaikan scene sebelumnya
    public GameObject mitraObjek;               // Opsional: Mitra Pengabdian. Muncul saat Scene 6 siap. Kosong = sudah ada dari awal
    public int levelMitra = 2;                  // Mitra ini milik Level 2. Di level lain (termasuk Level 5, yang punya peneliti sendiri) selalu disembunyikan

    [Header("Level Pengabdian")]
    public bool batasiLevel = true;             // true = kegiatan pengabdian hanya berfungsi di level yang terdaftar di bawah (level lain: ikon E tidak muncul, E tidak bekerja)
    public int[] levelBerfungsi = new int[] { 2, 5 };   // Level tempat pengabdian berfungsi (dibaca dari DaftarMisi.levelAktif). Default: level 2 dan 5, mati di level 3 dan 4

    [Header("Orang di Community Center (hanya muncul di level pengabdian)")]
    [Tooltip("Orang-orang yang ada di community center (peneliti / mitra di meja, penonton yang duduk, dll). Di Level 1, 3, dan 4 semuanya dihilangkan. Di Level 2 muncul seperti biasa. Di Level 5 muncul setelah Scene 3 Level 5 selesai (saat Scene 4 Level 5 siap).")]
    public GameObject[] orangObjek;
    [Tooltip("Script Scene 4 Level 5. Dipakai untuk tahu kapan Scene 3 Level 5 sudah selesai. Kosong = orang langsung muncul begitu Level 5 dimulai.")]
    public AdeganLevel5Scene4 scriptLevel5Scene4;
    public int levelTungguScene4 = 5;           // Level yang orangnya menunggu Scene 4 Level 5 siap dulu sebelum muncul

    [Header("Kursi")]
    public KursiPerpusInteraction kursiPengabdian;   // Kursi di community center (MC duduk sendiri dengan Space)
    public GameObject panahKeKursi;             // Opsional: panah penunjuk ke kursi. Muncul saat Scene 6 siap, hilang begitu MC duduk (tidak muncul lagi setelah itu)

    [Header("Sprite Duduk MC Level 5 (kursi tetap bisa diduduki sebelum adegan pengabdian Level 5 dipanggil)")]
    [Tooltip("Sprite MC level 5 saat duduk di kursi community center. Dipakai mulai Level Sprite Baru, bahkan sebelum Scene 4 Level 5 siap. Kosong = sprite duduk tidak diganti. Kalau kursi ini sudah memakai Objek Duduk MC Level 5 dari AdeganLevel5Scene4, kosongkan slot ini.")]
    public Sprite spriteDudukMCLevel5;
    public int levelSpriteBaru = 5;             // Mulai level ini, sprite duduk memakai sprite level 5

    [Header("Dialog Pertama (Mitra Pengabdian lalu Pemain)")]
    public GameObject[] boxDialog;              // Dua box dialog, dibuat di Hierarchy
    public KeyCode tombolLanjutBox = KeyCode.Space;
    public bool bolehKlikMouse = true;

    [Header("Kegiatan (Tekan E)")]
    public GameObject ikonE;                    // Ikon E (objek khusus Scene 6)
    public KeyCode tombolInteraksi = KeyCode.E;
    public GameObject canvasProgressBar;        // Objek induk bar hijau
    public Image circularProgressBar;           // Image bar (Image Type: Filled)
    public float durasiBar = 5f;                // Lama bar berputar (detik)

    [Header("Sound Effect Bar Berputar")]
    public AudioClip suaraBar;                  // File suara. Kosong = tanpa suara
    [Range(0f, 1f)] public float volumeSuaraBar = 1f;
    public bool suaraDiulang = true;            // true = suara diulang terus selama bar berputar
    public AudioSource audioSource;             // Kosong = dibuat otomatis di objek ini

    [Header("Hasil Setiap Selesai")]
    public int jumlahPoin = 5;                  // Poin yang didapat
    public int indexReward = 7;                 // Nomor reward di RewardManager (7 = Pengabdian, elemen ke-8; 6 = Seminar). -1 = tanpa reward
    public float biayaEnergi = 10f;             // Energi yang berkurang
    public EnergyBar energyBar;                 // Kosong = dicari otomatis

    [Header("Box Tutorial Setelah Bar Selesai")]
    public GameObject[] boxTutorial;            // Box tutorial (dibuat di Hierarchy), urut dari atas. Kosong = tanpa tutorial
    public GameObject overlayHitam;             // Opsional: panel hitam transparan di belakang box tutorial
    public bool hentikanWaktuSaatTutorial = true;
    public bool tutorialHanyaPertamaKali = true;   // true = tutorial hanya muncul di kegiatan pertama

    [Header("Cooldown (Bar Bulat)")]
    public float durasiCooldown = 45f;          // Jeda (detik) sebelum kegiatan bisa dikerjakan lagi
    public GameObject barCooldownBulat;         // Objek induk bar bulat cooldown
    public Image isiBarCooldown;                // Image bar (Image Type: Filled), terisi pelan-pelan
    public GameObject teksIstirahat;            // Opsional: teks "Tunggu sebentar" saat E ditekan selama cooldown
    public float lamaTeksIstirahat = 1.5f;

    [Header("Efek Kursi Saat Cooldown (seperti layar laptop redup)")]
    public SpriteRenderer[] spriteKursiRedup;   // Gambar kursi yang diredupkan selama cooldown (kalau kursi berupa sprite sendiri)
    public GameObject bayanganKursi;            // Opsional: lapisan gelap semi-transparan di atas kursi (kalau kursi menyatu dengan peta)
    public Color warnaCooldown = new Color(0.45f, 0.45f, 0.45f, 1f);   // Warna kursi saat redup

    [Header("Setelah Kegiatan Pertama Selesai")]
    public UnityEvent saatKegiatanPertamaSelesai;   // Opsional: untuk menyambung ke scene berikutnya (Evaluasi)

    private bool siap = false;
    private bool orangDisembunyikan = false;
    private bool dialogSelesai = false;
    private bool sedangBerjalan = false;
    private bool cooldownAktif = false;
    private bool kegiatanPertamaDilaporkan = false;
    private bool tutorialSudahTampil = false;
    private float cooldownSelesaiPada = 0f;
    private float teksSembunyiPada = 0f;
    private float waktuSiapE = 0f;
    private bool panahKursiSelesai = false;     // true setelah MC duduk: panah ke kursi tidak muncul lagi
    private Color[] warnaAsli;                  // Warna asli sprite kursi, untuk dikembalikan setelah cooldown

    public bool SedangSibuk { get { return sedangBerjalan; } }

    void Start()
    {
        siap = langsungSiap;

        SembunyikanSemua(boxDialog);
        SembunyikanSemua(boxTutorial);
        if (overlayHitam != null) overlayHitam.SetActive(false);
        if (ikonE != null) ikonE.SetActive(false);
        if (panahKeKursi != null) panahKeKursi.SetActive(siap);
        if (canvasProgressBar != null) canvasProgressBar.SetActive(false);
        if (barCooldownBulat != null) barCooldownBulat.SetActive(false);
        if (teksIstirahat != null) teksIstirahat.SetActive(false);

        if (energyBar == null) energyBar = FindFirstObjectByType<EnergyBar>();

        if (spriteKursiRedup != null)
        {
            warnaAsli = new Color[spriteKursiRedup.Length];
            for (int i = 0; i < spriteKursiRedup.Length; i++)
            {
                if (spriteKursiRedup[i] != null) warnaAsli[i] = spriteKursiRedup[i].color;
            }
        }
        if (bayanganKursi != null) bayanganKursi.SetActive(false);

        AturMitra();

        PerbaruiOrang();
    }

    void OnDisable()
    {
        HentikanSuaraBar();
    }

    // ---------- Sound effect bar berputar ----------
    private void MulaiSuaraBar()
    {
        if (suaraBar == null) return;
        if (PengaturanAudio.SuaraMati) return;   // ikut pengaturan suara dari menu

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;   // suara 2D: sama keras di mana pun posisi kamera
        }

        audioSource.clip = suaraBar;
        audioSource.loop = suaraDiulang;
        audioSource.volume = volumeSuaraBar;
        audioSource.Play();
    }

    private void HentikanSuaraBar()
    {
        if (audioSource != null && audioSource.isPlaying && audioSource.clip == suaraBar)
            audioSource.Stop();
    }

    // Dipanggil dari event scene sebelumnya (mis. "Saat Adegan Selesai" di Scene 5)
    public void SiapkanScene()
    {
        siap = true;
        AturMitra();
        if (panahKeKursi != null && !panahKursiSelesai) panahKeKursi.SetActive(true);
        Debug.Log("[Adegan L2-S6] Scene 6 siap, menunggu MC duduk di kursi community center.");
    }

    // Menu tes: saat Play, klik kanan judul komponen ini di Inspector, lalu pilih menu ini
    [ContextMenu("Tes Siap (Scene 6 langsung siap)")]
    private void TesSiap()
    {
        SiapkanScene();
    }

    // True kalau level game sudah mencapai Level Sprite Baru (Level 5) dan sprite level 5 sudah diisi
    private bool SpriteBaruAktif()
    {
        return spriteDudukMCLevel5 != null && DaftarMisi.levelAktif >= levelSpriteBaru;
    }

    // Di Level 5, kursi tetap bisa diduduki sebelum adegan pengabdian Level 5 dipanggil, tapi spritenya sprite level 5.
    // Sprite dipasang ke gambar duduk kursi (harus sebelum MC duduk). Di level lain sprite tidak diubah.
    private void TerapkanSpriteMC()
    {
        if (!SpriteBaruAktif()) return;
        if (kursiPengabdian == null || kursiPengabdian.spriteDuduk == null) return;

        SpriteRenderer sr = kursiPengabdian.spriteDuduk.GetComponentInChildren<SpriteRenderer>(true);
        if (sr != null && sr.sprite != spriteDudukMCLevel5) sr.sprite = spriteDudukMCLevel5;
    }

    // Mitra hanya boleh tampil di Level Mitra (Level 2) dan setelah Scene 6 siap. Level 5 punya peneliti sendiri
    private bool MitraBolehTampil()
    {
        return siap && DaftarMisi.levelAktif == levelMitra;
    }

    private void AturMitra()
    {
        if (mitraObjek == null) return;

        bool tampil = MitraBolehTampil();
        if (mitraObjek.activeSelf != tampil) mitraObjek.SetActive(tampil);
    }

    // Orang di community center: hanya ada di level pengabdian. Level lain dihilangkan.
    // Di Level 5 mereka menunggu Scene 3 Level 5 selesai (Scene 4 Level 5 siap).
    private bool OrangBolehTampil()
    {
        if (batasiLevel && !LevelBerfungsi()) return false;

        if (DaftarMisi.levelAktif == levelTungguScene4 && scriptLevel5Scene4 != null)
            return scriptLevel5Scene4.SudahSiap;

        return true;
    }

    // Public supaya Scene 4 Level 5 bisa memanggilnya tepat sebelum script ini dimatikan
    public void PerbaruiOrang()
    {
        AturMitra();

        bool boleh = OrangBolehTampil();

        if (!boleh)
        {
            // Dijaga tiap frame, supaya kalau ada script lain yang menyalakan mereka, langsung dimatikan lagi
            if (orangObjek != null)
            {
                foreach (GameObject o in orangObjek)
                {
                    if (o != null && o.activeSelf) o.SetActive(false);
                }
            }

            orangDisembunyikan = true;
        }
        else if (orangDisembunyikan)
        {
            if (orangObjek != null)
            {
                foreach (GameObject o in orangObjek)
                {
                    if (o != null) o.SetActive(true);
                }
            }

            orangDisembunyikan = false;
        }
    }

    void Update()
    {
        // Level 5: sprite duduk kursi dijaga tetap sprite level 5, walau adegan pengabdian Level 5 belum dipanggil
        TerapkanSpriteMC();

        PerbaruiOrang();

        // Teks "istirahat" hilang otomatis
        if (teksIstirahat != null && teksIstirahat.activeSelf && Time.time >= teksSembunyiPada)
            teksIstirahat.SetActive(false);

        // Bar bulat cooldown terisi pelan-pelan
        if (cooldownAktif)
        {
            float sisa = Mathf.Max(0f, cooldownSelesaiPada - Time.time);
            if (isiBarCooldown != null && durasiCooldown > 0f)
                isiBarCooldown.fillAmount = 1f - (sisa / durasiCooldown);

            if (Time.time >= cooldownSelesaiPada) SelesaiCooldown();
        }

        // Panah ke kursi: hilang begitu MC duduk, dan tidak menyala lagi setelahnya
        if (panahKeKursi != null && siap)
        {
            if (kursiPengabdian != null && kursiPengabdian.sedangDuduk) panahKursiSelesai = true;
            if (panahKursiSelesai && panahKeKursi.activeSelf) panahKeKursi.SetActive(false);
        }

        // Level 3 dan 4: pengabdian mati. Aktif lagi di level 5 (progres dialog dan cooldown tetap)
        if (batasiLevel && !LevelBerfungsi())
        {
            if (ikonE != null) ikonE.SetActive(false);
            if (panahKeKursi != null && panahKeKursi.activeSelf) panahKeKursi.SetActive(false);
            return;
        }

        if (!siap || sedangBerjalan)
        {
            if (ikonE != null) ikonE.SetActive(false);
            return;
        }

        bool duduk = (kursiPengabdian == null) || kursiPengabdian.sedangDuduk;

        // Dialog pertama: mulai begitu MC duduk
        if (!dialogSelesai)
        {
            if (duduk) StartCoroutine(AlurDialog());
            return;
        }

        bool bolehTekanE = Time.time - waktuSiapE >= 0.4f;

        // Selama cooldown, E tidak memulai kegiatan
        if (Time.time < cooldownSelesaiPada)
        {
            if (ikonE != null) ikonE.SetActive(false);

            if (duduk && bolehTekanE && Input.GetKeyDown(tombolInteraksi) && teksIstirahat != null)
            {
                teksIstirahat.SetActive(true);
                teksSembunyiPada = Time.time + lamaTeksIstirahat;
            }
            return;
        }

        if (ikonE != null) ikonE.SetActive(duduk);

        if (duduk && bolehTekanE && Input.GetKeyDown(tombolInteraksi))
            StartCoroutine(AlurKegiatan());
    }

    private bool LevelBerfungsi()
    {
        if (levelBerfungsi == null) return true;

        foreach (int l in levelBerfungsi)
        {
            if (l == DaftarMisi.levelAktif) return true;
        }

        return false;
    }

    private void SembunyikanSemua(GameObject[] daftar)
    {
        if (daftar == null) return;

        foreach (GameObject b in daftar)
        {
            if (b != null) b.SetActive(false);
        }
    }

    // Dua dialog, hanya sekali (saat MC pertama kali duduk)
    private IEnumerator AlurDialog()
    {
        sedangBerjalan = true;
        Debug.Log("[Adegan L2-S6] MC duduk di kursi community center, dialog dimulai.");

        if (kursiPengabdian != null) kursiPengabdian.TerkunciEksternal = true;

        yield return new WaitForSeconds(0.5f);

        if (boxDialog == null || boxDialog.Length == 0)
            Debug.LogWarning("[Adegan L2-S6] Box Dialog masih kosong di Inspector, dialog dilewati.");
        else
            yield return StartCoroutine(TampilkanBoxBerurutan(boxDialog));

        if (kursiPengabdian != null) kursiPengabdian.TerkunciEksternal = false;

        dialogSelesai = true;
        waktuSiapE = Time.time;
        sedangBerjalan = false;
    }

    // Satu kali kegiatan: bar hijau, poin, reward, energi, cooldown
    private IEnumerator AlurKegiatan()
    {
        sedangBerjalan = true;
        if (ikonE != null) ikonE.SetActive(false);

        // MC tidak bisa berdiri selama kegiatan berjalan
        if (kursiPengabdian != null) kursiPengabdian.TerkunciEksternal = true;

        // 1. Bar hijau berputar
        if (canvasProgressBar != null) canvasProgressBar.SetActive(true);
        if (circularProgressBar != null) circularProgressBar.fillAmount = 0f;

        // Suara mulai bersamaan dengan bar berputar
        MulaiSuaraBar();

        float timer = 0f;
        while (timer < durasiBar)
        {
            timer += Time.deltaTime;
            if (circularProgressBar != null) circularProgressBar.fillAmount = timer / durasiBar;
            yield return null;
        }

        // Suara berhenti saat bar penuh
        HentikanSuaraBar();

        if (circularProgressBar != null) circularProgressBar.fillAmount = 1f;
        yield return new WaitForSeconds(0.3f);
        if (canvasProgressBar != null) canvasProgressBar.SetActive(false);

        // 2. Poin
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(jumlahPoin);
            Debug.Log("[Adegan L2-S6] Pengabdian selesai! Skor bertambah +" + jumlahPoin);
        }
        else
        {
            Debug.LogWarning("[Adegan L2-S6] ScoreManager.Instance tidak ditemukan di Scene!");
        }

        // 3. Reward muncul sendiri begitu bar selesai (hilang sendiri)
        bool tampilkanTutorial = boxTutorial != null && boxTutorial.Length > 0
                                 && (!tutorialHanyaPertamaKali || !tutorialSudahTampil);

        if (indexReward >= 0 && RewardManager.Instance != null)
        {
            yield return StartCoroutine(RewardManager.Instance.RewardRoutine(indexReward));

            // Kalau tutorial menyusul, tunggu box reward hilang dulu supaya tidak bertumpuk
            if (tampilkanTutorial)
                yield return new WaitForSecondsRealtime(RewardManager.Instance.lamaTampil + 0.3f);
        }

        // 3b. Box tutorial (Space untuk lanjut)
        if (tampilkanTutorial)
        {
            tutorialSudahTampil = true;

            if (hentikanWaktuSaatTutorial) Time.timeScale = 0f;
            // Overlay dinyalakan per box di TampilkanBoxBerurutan, supaya box selalu tampil di ATAS overlay
            yield return StartCoroutine(TampilkanBoxBerurutan(boxTutorial, overlayHitam));

            if (overlayHitam != null) overlayHitam.SetActive(false);
            if (hentikanWaktuSaatTutorial) Time.timeScale = 1f;
        }

        // 4. Energi berkurang, lalu cek apakah habis
        if (energyBar != null)
        {
            energyBar.DecreaseEnergy(biayaEnergi);
            energyBar.CekEnergiHabis();
        }

        // 5. Cooldown (bar bulat)
        MulaiCooldown();

        if (kursiPengabdian != null) kursiPengabdian.TerkunciEksternal = false;
        sedangBerjalan = false;

        // 6. Laporkan kegiatan pertama selesai (sekali saja)
        if (!kegiatanPertamaDilaporkan)
        {
            kegiatanPertamaDilaporkan = true;
            saatKegiatanPertamaSelesai.Invoke();
            Debug.Log("[Adegan L2-S6] Kegiatan pertama selesai.");
        }
    }

    private void MulaiCooldown()
    {
        cooldownSelesaiPada = Time.time + durasiCooldown;
        cooldownAktif = true;

        if (barCooldownBulat == null || isiBarCooldown == null)
            Debug.LogWarning("[Adegan L2-S6] Bar Cooldown Bulat atau Isi Bar Cooldown belum diisi di Inspector, jadi bar tidak tampil.");

        if (isiBarCooldown != null) isiBarCooldown.fillAmount = 0f;
        if (barCooldownBulat != null) barCooldownBulat.SetActive(true);

        // Kursi meredup seperti layar laptop saat cooldown
        RedupkanKursi(true);
    }

    private void SelesaiCooldown()
    {
        cooldownAktif = false;
        if (barCooldownBulat != null) barCooldownBulat.SetActive(false);

        // Kursi terang lagi, siap dipakai
        RedupkanKursi(false);
        Debug.Log("[Adegan L2-S6] Cooldown selesai, kegiatan siap dikerjakan lagi.");
    }

    private void RedupkanKursi(bool redup)
    {
        if (spriteKursiRedup != null)
        {
            for (int i = 0; i < spriteKursiRedup.Length; i++)
            {
                if (spriteKursiRedup[i] == null) continue;

                spriteKursiRedup[i].color = redup
                    ? warnaCooldown
                    : ((warnaAsli != null && i < warnaAsli.Length) ? warnaAsli[i] : Color.white);
            }
        }

        if (bayanganKursi != null) bayanganKursi.SetActive(redup);
    }

    // Box tampil satu per satu: Space (atau klik kiri) menutup box dan lanjut ke berikutnya
    // Kalau overlay diisi: overlay ditaruh tepat di belakang box (box selalu di atas overlay, tidak tertutup)
    private IEnumerator TampilkanBoxBerurutan(GameObject[] daftar, GameObject overlay = null)
    {
        foreach (GameObject box in daftar)
        {
            if (box == null) continue;

            if (overlay != null)
                UrutanUI.TampilkanDiAtasOverlay(overlay, box);   // overlay aktif, lalu box di atasnya
            else
                box.SetActive(true);

            // Jeda singkat (waktu nyata) supaya tombol yang masih tertekan tidak langsung menutup box
            yield return new WaitForSecondsRealtime(0.25f);

            while (!(Input.GetKeyDown(tombolLanjutBox) || (bolehKlikMouse && Input.GetMouseButtonDown(0))))
                yield return null;

            box.SetActive(false);
        }
    }
}