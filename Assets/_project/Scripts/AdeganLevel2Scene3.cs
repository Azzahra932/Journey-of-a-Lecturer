using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Level 2 - Scene 3 (Mengikuti penelitian), Lokasi: Research Center
//   1. MC masuk zona Research Center (setelah Scene 2 selesai): MC langsung duduk di kursi, Peneliti sudah duduk di sana
//   2. Dua box dialog (Peneliti, lalu Pemain), Space untuk lanjut
//   3. Box tutorial pertama (setelah percakapan dengan Peneliti)
//   4. MC dilepas. Saat MC mendekati mesin penelitian (mesin biru), ikon E muncul. Tekan E: muncul dua box pilihan (Jujur / Curang)
//   5. Setelah memilih: bar hijau berputar, poin bertambah, box tutorial kedua (sekali saja), reward, energi berkurang
//   6. MC dibebaskan, lalu cooldown (bar bulat terisi pelan-pelan, mesin meredup). Event "Saat Adegan Selesai" dipanggil SEKALI (pengerjaan pertama)
//   7. Setelah cooldown selesai, mesin bisa dipakai lagi (berulang terus, tanpa dialog). Selama cooldown, E hanya memunculkan teks "istirahat"
//
// Pasang script ini di objek zona yang punya Collider2D dengan Is Trigger dicentang (di Research Center).
// Interaksi mesin TIDAK butuh collider: cukup objek kosong "Titik Mesin" di mesin, jaraknya dihitung dari titik itu.
// Cara menyambung ke Scene 2: di LaptopKelas, event "Saat Mengajar Pertama Level 2 Selesai",
// tambahkan objek ini dan pilih fungsi SiapkanScene.
public class AdeganLevel2Scene3 : MonoBehaviour
{
    [Header("Syarat Mulai")]
    public bool langsungSiap = false;           // Centang untuk tes tanpa menyelesaikan Scene 2 dulu
    public string tagPemain = "Player";

    [Header("Referensi")]
    public InteractiveDesk kursiPeneliti;       // Kursi di Research Center (komponen InteractiveDesk, isi Sit Point)
    public Sprite spriteDudukLevel2;            // Opsional: sprite MC level 2 saat duduk di kursi ini. Dipasang saat adegan mulai, jadi level 1 (bimbingan) tidak terpengaruh
    public bool matikanBimbinganDiKursi = true; // true = di level 2 kursi ini tidak lagi memicu bimbingan mahasiswa (Scene 3 level 1)
    public bool dudukOtomatis = false;          // false = MC duduk sendiri (jalan ke kursi, tekan tombol duduk), dialog baru muncul setelah MC duduk. true = MC langsung dipindah duduk saat masuk zona
    public GameObject penelitiObjek;            // Opsional: Peneliti yang baru dimunculkan saat Scene 3 siap. Kosong = Peneliti sudah ada dari awal

    [Header("Box Dialog (dibuat di Hierarchy, urut: Peneliti lalu Pemain)")]
    public GameObject[] boxDialog;
    public KeyCode tombolLanjutBox = KeyCode.Space;
    public bool bolehKlikMouse = true;
    public float jedaSebelumDialog = 1f;        // Jeda (detik) setelah MC duduk sebelum dialog pertama muncul

    [Header("Box Tutorial 1 (muncul setelah percakapan dengan Peneliti)")]
    public GameObject[] boxTutorialSetelahDialog;

    [Header("Level Mesin")]
    public bool hanyaDiLevelTertentu = true;    // true = mesin hanya berfungsi di level di bawah (level lain: ikon E dan panah tidak muncul, E tidak bekerja)
    public int levelMesin = 2;                  // Level tempat mesin berfungsi (dibaca dari DaftarMisi.levelAktif)
    public GameObject[] objekLevel2Disembunyikan;   // Opsional: objek khusus Level 2 yang harus hilang di level setelahnya (mesin biru, meja peneliti, dll). Peneliti dan tampilan cooldown/ikon sudah otomatis. Ruangan ini dipakai bimbingan mahasiswa di Level 3

    [Header("Mesin Penelitian (ikon E muncul saat MC mendekat)")]
    public Transform titikMesin;                // Objek kosong di mesin biru. Kosong = pakai posisi Ikon E
    public float jarakInteraksi = 1.2f;         // Jarak MC ke titik mesin supaya ikon E muncul (lingkaran hijau terlihat di Scene saat objek ini dipilih)
    public GameObject ikonE;                    // Ikon "E" di mesin biru
    public GameObject panahKeMesin;             // Opsional: panah penunjuk ke mesin biru. Muncul setelah dialog dan tutorial pertama selesai, hilang saat MC mendekat (ikon E muncul)
    public bool panahHanyaPertamaKali = true;   // true = panah hanya muncul sebelum pengerjaan pertama (aktivitas berulang tidak memunculkan panah lagi)
    public KeyCode tombolInteraksi = KeyCode.E;

    [Header("Pilihan Jujur / Curang")]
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

    [Header("Hasil Setelah Bar Selesai")]
    public int jumlahPoin = 15;                 // Poin yang didapat (tiap kali selesai)
    public GameObject[] boxTutorialSetelahBar;  // Box tutorial 2 (muncul setelah bar hijau selesai)
    public bool tutorialBarSekaliSaja = true;   // true = tutorial 2 hanya muncul pada pengerjaan pertama
    public int indexReward = 2;                 // Nomor reward di RewardManager (harus sudah ada). -1 = tanpa reward
    public float biayaEnergi = 15f;             // Energi yang berkurang setelah selesai (tiap kali)
    public EnergyBar energyBar;                 // Kosong = dicari otomatis

    [Header("Aktivitas Berulang")]
    public bool bisaDiulang = true;             // true = setelah cooldown selesai, mesin penelitian bisa dipakai lagi (berulang terus)

    [Header("Cooldown (Bar Bulat)")]
    public float durasiCooldown = 45f;          // Jeda (detik) sebelum mesin bisa dipakai lagi
    public GameObject barCooldownBulat;         // Objek induk bar bulat cooldown
    public Image isiBarCooldown;                // Image bar (Image Type: Filled), terisi pelan-pelan
    public GameObject teksIstirahat;            // Opsional: teks "Tunggu sebentar" saat E ditekan selama cooldown
    public float lamaTeksIstirahat = 1.5f;

    [Header("Efek Mesin Saat Cooldown (redup)")]
    public SpriteRenderer[] spriteMesinRedup;   // Gambar mesin yang diredupkan selama cooldown (kalau mesin berupa sprite sendiri)
    public GameObject bayanganMesin;            // Opsional: lapisan gelap semi-transparan di atas mesin (kalau mesin menyatu dengan peta)
    public Color warnaCooldown = new Color(0.45f, 0.45f, 0.45f, 1f);   // Warna mesin saat redup

    [Header("Pengaturan Box Tutorial")]
    public GameObject overlayHitam;             // Opsional: panel hitam transparan di belakang box tutorial
    public bool hentikanWaktuSaatTutorial = true;

    [Header("Setelah Adegan Selesai")]
    public UnityEvent saatAdeganSelesai;        // Dipanggil sekali, setelah pengerjaan pertama selesai (untuk menyambung ke scene berikutnya)

    private bool siap = false;
    private bool sudahJalan = false;
    private bool peringatanBelumSiap = false;   // supaya log "belum siap" hanya muncul sekali
    private int pilihan = 0;                    // 0 = belum memilih, 1 = jujur, 2 = curang

    private bool sedangKegiatan = false;        // True selama pilihan, bar, tutorial, dan reward berjalan
    private bool cooldownAktif = false;
    private float cooldownSelesaiPada = 0f;
    private float teksSembunyiPada = 0f;
    private Color[] warnaAsli;                  // Warna asli sprite mesin, untuk dikembalikan setelah cooldown
    private bool cooldownDibatalkan = false;    // True kalau ResetCooldown dipanggil saat kegiatan masih berjalan: cooldown tidak dimulai setelahnya

    // True selama kegiatan berjalan (bisa dipakai pop-up level selesai untuk menunggu)
    public bool SedangSibuk { get { return sedangKegiatan; } }

    void Start()
    {
        siap = langsungSiap;

        SembunyikanSemua(boxDialog);
        SembunyikanSemua(boxTutorialSetelahDialog);
        SembunyikanSemua(boxTutorialSetelahBar);
        if (ikonE != null) ikonE.SetActive(false);
        if (panahKeMesin != null) panahKeMesin.SetActive(false);
        if (boxPilihan1 != null) boxPilihan1.SetActive(false);
        if (boxPilihan2 != null) boxPilihan2.SetActive(false);
        if (canvasProgressBar != null) canvasProgressBar.SetActive(false);
        if (barCooldownBulat != null) barCooldownBulat.SetActive(false);
        if (teksIstirahat != null) teksIstirahat.SetActive(false);
        if (bayanganMesin != null) bayanganMesin.SetActive(false);

        if (spriteMesinRedup != null)
        {
            warnaAsli = new Color[spriteMesinRedup.Length];
            for (int i = 0; i < spriteMesinRedup.Length; i++)
            {
                if (spriteMesinRedup[i] != null) warnaAsli[i] = spriteMesinRedup[i].color;
            }
        }

        if (tombolJujur != null) tombolJujur.onClick.AddListener(PilihJujur);
        if (tombolCurang != null) tombolCurang.onClick.AddListener(PilihCurang);

        if (energyBar == null) energyBar = FindFirstObjectByType<EnergyBar>();

        // Pengaman: script ini hanya boleh dipasang di SATU objek (objek zona yang punya Collider2D)
        AdeganLevel2Scene3[] semua = FindObjectsByType<AdeganLevel2Scene3>(FindObjectsSortMode.None);
        if (semua.Length > 1)
            Debug.LogWarning("[Adegan L2-S3] Ada " + semua.Length + " objek yang memasang script AdeganLevel2Scene3. Pakai satu saja (objek zona), dan sambungkan event LaptopKelas ke objek itu.");

        // Kalau Peneliti baru dimunculkan saat Scene 3 siap, sembunyikan dulu
        if (penelitiObjek != null && !siap) penelitiObjek.SetActive(false);
    }

    void OnDestroy()
    {
        if (tombolJujur != null) tombolJujur.onClick.RemoveListener(PilihJujur);
        if (tombolCurang != null) tombolCurang.onClick.RemoveListener(PilihCurang);
    }

    // Level setelah level mesin (Level 3, 4, 5): ruangan ini bukan lagi tempat penelitian Level 2.
    // Peneliti, mesin, ikon, panah, dan cooldown dihilangkan, dan adegan ini tidak bisa mulai lagi
    private bool LevelSudahLewat()
    {
        return hanyaDiLevelTertentu && DaftarMisi.levelAktif > levelMesin;
    }

    private bool level2DibersihkanSekali = false;

    private void BersihkanLevel2()
    {
        if (penelitiObjek != null && penelitiObjek.activeSelf) penelitiObjek.SetActive(false);

        if (ikonE != null && ikonE.activeSelf) ikonE.SetActive(false);
        if (panahKeMesin != null && panahKeMesin.activeSelf) panahKeMesin.SetActive(false);
        if (barCooldownBulat != null && barCooldownBulat.activeSelf) barCooldownBulat.SetActive(false);
        if (teksIstirahat != null && teksIstirahat.activeSelf) teksIstirahat.SetActive(false);

        if (objekLevel2Disembunyikan != null)
        {
            foreach (GameObject o in objekLevel2Disembunyikan)
            {
                if (o != null && o.activeSelf) o.SetActive(false);
            }
        }

        if (!level2DibersihkanSekali)
        {
            level2DibersihkanSekali = true;
            cooldownAktif = false;
            cooldownSelesaiPada = 0f;
            RedupkanMesin(false);
            if (bayanganMesin != null) bayanganMesin.SetActive(false);
            Debug.Log("[Adegan L2-S3] Level " + DaftarMisi.levelAktif + ": Peneliti dan mesin Level 2 dihilangkan (ruangan dipakai Level 3).");
        }
    }

    void Update()
    {
        if (LevelSudahLewat())
        {
            BersihkanLevel2();
            return;
        }

        level2DibersihkanSekali = false;

        // Teks "istirahat" hilang otomatis
        if (teksIstirahat != null && teksIstirahat.activeSelf && Time.time >= teksSembunyiPada)
            teksIstirahat.SetActive(false);

        // Bar bulat cooldown terisi pelan-pelan, lalu hilang saat selesai
        if (cooldownAktif)
        {
            float sisa = Mathf.Max(0f, cooldownSelesaiPada - Time.time);
            if (isiBarCooldown != null && durasiCooldown > 0f)
                isiBarCooldown.fillAmount = 1f - (sisa / durasiCooldown);

            if (Time.time >= cooldownSelesaiPada) SelesaiCooldown();
        }
    }

    // Lingkaran hijau di tab Scene (saat objek ini dipilih): area MC bisa menekan E di mesin
    void OnDrawGizmosSelected()
    {
        Transform acuan = AcuanMesin();
        if (acuan == null) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(acuan.position, jarakInteraksi);
    }

    private Transform AcuanMesin()
    {
        if (titikMesin != null) return titikMesin;
        if (ikonE != null) return ikonE.transform;
        return null;
    }

    // Dipanggil dari event "Saat Mengajar Pertama Level 2 Selesai" di LaptopKelas
    public void SiapkanScene()
    {
        if (LevelSudahLewat()) return;   // level 3 ke atas: Peneliti tidak dimunculkan lagi
        siap = true;
        NonaktifkanBimbingan();
        if (penelitiObjek != null) penelitiObjek.SetActive(true);
        Debug.Log("[Adegan L2-S3] Scene 3 siap, menunggu MC masuk Research Center.");
    }

    void OnTriggerEnter2D(Collider2D other) { CobaMulai(other); }
    void OnTriggerStay2D(Collider2D other) { CobaMulai(other); }

    private void CobaMulai(Collider2D other)
    {
        if (sudahJalan) return;
        if (LevelSudahLewat()) return;   // level 3 ke atas: adegan Level 2 tidak bisa mulai
        if (!other.CompareTag(tagPemain)) return;

        // "Langsung Siap" dibaca di sini (bukan hanya di Start) supaya bisa dicentang saat game sedang Play
        if (!siap && !langsungSiap)
        {
            if (!peringatanBelumSiap)
            {
                peringatanBelumSiap = true;
                Debug.Log("[Adegan L2-S3] MC masuk zona, tapi Scene 3 belum siap. Centang 'Langsung Siap' untuk tes, atau selesaikan Scene 2 (event LaptopKelas harus tersambung ke SiapkanScene).");
            }
            return;
        }

        sudahJalan = true;
        Debug.Log("[Adegan L2-S3] MC masuk zona, adegan dimulai.");
        StartCoroutine(Alur());
    }

    // Menu tes: saat Play, klik kanan judul komponen ini di Inspector, lalu pilih menu ini
    [ContextMenu("Tes Adegan (langsung mulai)")]
    private void TesAdegan()
    {
        if (sudahJalan) return;
        siap = true;
        sudahJalan = true;
        StartCoroutine(Alur());
    }

    // Laporan di Console: pose MC saat dialog akan dimulai (untuk mencari tahu kenapa MC terlihat berdiri)
    private void LaporPoseDuduk()
    {
        GameObject p = GameObject.FindGameObjectWithTag(tagPemain);
        if (p == null)
        {
            Debug.LogWarning("[Adegan L2-S3] Objek MC (tag '" + tagPemain + "') tidak ditemukan.");
            return;
        }

        SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        Animator an = p.GetComponent<Animator>();

        string namaSprite = (sr != null && sr.sprite != null) ? sr.sprite.name : "-";
        string namaSitKursi = (kursiPeneliti != null && kursiPeneliti.sitSprite != null) ? kursiPeneliti.sitSprite.name : "-";

        Debug.Log("[Adegan L2-S3] Pose MC saat dialog: objek=" + p.name
            + ", sprite=" + namaSprite
            + ", Sit Sprite kursi=" + namaSitKursi
            + ", Animator aktif=" + (an != null && an.enabled)
            + ", Simulated=" + (rb != null && rb.simulated));
    }

    // Di level 2 kursi ini dipakai untuk ngobrol dengan Peneliti, jadi duduk lewat tombol tidak boleh memicu bimbingan level 1 lagi
    private void NonaktifkanBimbingan()
    {
        if (!matikanBimbinganDiKursi || kursiPeneliti == null) return;

        if (kursiPeneliti.bimbinganScript != null)
        {
            kursiPeneliti.bimbinganScript = null;
            Debug.Log("[Adegan L2-S3] Bimbingan level 1 dilepas dari kursi ini.");
        }
    }

    // Menyembunyikan Peneliti (tidak dipanggil otomatis: Peneliti dihilangkan oleh AdeganLevel2Scene4 saat MC tiba di perpustakaan). Bisa dipakai di PemulihProgres saat Continue lewat Scene 4
    public void SembunyikanPeneliti()
    {
        if (penelitiObjek == null) return;
        penelitiObjek.SetActive(false);
    }

    public void PilihJujur()
    {
        if (pilihan == 0) pilihan = 1;
    }

    public void PilihCurang()
    {
        if (pilihan == 0) pilihan = 2;
    }

    private void SembunyikanSemua(GameObject[] daftar)
    {
        if (daftar == null) return;

        foreach (GameObject b in daftar)
        {
            if (b != null) b.SetActive(false);
        }
    }

    private IEnumerator Alur()
    {
        NonaktifkanBimbingan();

        // Peneliti dimunculkan (kalau tadinya disembunyikan)
        if (penelitiObjek != null) penelitiObjek.SetActive(true);

        // 1. MC duduk di kursi. Otomatis (langsung dipindah), atau menunggu MC duduk sendiri di kursi
        if (kursiPeneliti != null)
        {
            if (spriteDudukLevel2 != null) kursiPeneliti.sitSprite = spriteDudukLevel2;

            if (dudukOtomatis)
            {
                kursiPeneliti.DudukUntukAdegan();
            }
            else
            {
                Debug.Log("[Adegan L2-S3] Menunggu MC duduk sendiri di kursi Research Center.");

                // Dialog baru dipanggil setelah MC benar-benar duduk
                while (!kursiPeneliti.SedangDuduk) yield return null;
            }

            // MC dikunci di kursi selama dialog dan tutorial pertama
            kursiPeneliti.TerkunciEksternal = true;
        }
        else
        {
            Debug.LogWarning("[Adegan L2-S3] Kursi Peneliti belum diisi di Inspector, MC tidak didudukkan.");
        }

        // Mode Duduk Otomatis: pastikan MC sudah berada di titik duduk (maksimal 0,5 detik).
        // Mode duduk sendiri tidak perlu menunggu, karena dialog baru dipanggil setelah MC duduk.
        if (dudukOtomatis && kursiPeneliti != null)
        {
            GameObject pemainObj = GameObject.FindGameObjectWithTag(tagPemain);
            float tunggu = 0f;

            while (tunggu < 0.5f)
            {
                bool sudahDuduk = kursiPeneliti.SedangDuduk;
                bool diTitikDuduk = kursiPeneliti.sitPoint == null || pemainObj == null ||
                    Vector2.Distance(kursiPeneliti.sitPoint.position, pemainObj.transform.position) < 0.1f;

                if (sudahDuduk && diTitikDuduk) break;

                tunggu += Time.deltaTime;
                yield return null;
            }
        }

        // Jeda singkat supaya MC terlihat duduk dulu, baru dialog dipanggil
        yield return new WaitForSeconds(jedaSebelumDialog);

        LaporPoseDuduk();
        Debug.Log("[Adegan L2-S3] MC sudah duduk, dialog dipanggil.");

        // 2. Dua box dialog
        if (boxDialog == null || boxDialog.Length == 0)
            Debug.LogWarning("[Adegan L2-S3] Box Dialog masih kosong di Inspector, dialog dilewati.");
        else
            yield return StartCoroutine(TampilkanBoxBerurutan(boxDialog));

        // 3. Box tutorial pertama
        if (boxTutorialSetelahDialog == null || boxTutorialSetelahDialog.Length == 0)
            Debug.LogWarning("[Adegan L2-S3] Box Tutorial Setelah Dialog masih kosong di Inspector, dilewati.");
        else
            yield return StartCoroutine(TampilkanTutorial(boxTutorialSetelahDialog));

        // 4. MC dilepas. Ikon E muncul saat MC mendekati mesin, tunggu E ditekan
        if (kursiPeneliti != null) kursiPeneliti.TerkunciEksternal = false;

        // Kegiatan di mesin: pertama kali lengkap dengan tutorial, lalu berulang (dengan cooldown) selama Bisa Diulang dicentang
        bool pertamaKali = true;

        while (true)
        {
            yield return StartCoroutine(TungguInteraksiMesin(pertamaKali || !panahHanyaPertamaKali));
            yield return StartCoroutine(AlurKegiatan(pertamaKali));

            pertamaKali = false;

            if (!bisaDiulang) break;
        }
    }

    // ---------- Satu kali kegiatan di mesin: pilihan, bar hijau, poin, tutorial, reward, energi, cooldown ----------
    private IEnumerator AlurKegiatan(bool pertamaKali)
    {
        sedangKegiatan = true;

        // MC dikunci selama pilihan, bar, dan tutorial kedua
        KunciPemain(true);
        if (kursiPeneliti != null) kursiPeneliti.TerkunciEksternal = true;

        // 5. Dua box pilihan (jujur / curang)
        pilihan = 0;
        if (boxPilihan1 != null) boxPilihan1.SetActive(true);
        if (boxPilihan2 != null) boxPilihan2.SetActive(true);

        while (pilihan == 0) yield return null;

        if (boxPilihan1 != null) boxPilihan1.SetActive(false);
        if (boxPilihan2 != null) boxPilihan2.SetActive(false);

        float durasi = durasiJujur;

        if (pilihan == 2)
        {
            durasi = durasiCurang;

            if (IntegritasManager.Instance != null)
                IntegritasManager.Instance.ReduceIntegritas(penguranganIntegritasCurang);
            else
                Debug.LogWarning("[Adegan L2-S3] IntegritasManager.Instance tidak ditemukan di Scene!");
        }

        // 6. Bar hijau berputar
        if (canvasProgressBar != null) canvasProgressBar.SetActive(true);
        if (circularProgressBar != null) circularProgressBar.fillAmount = 0f;

        float timer = 0f;
        while (timer < durasi)
        {
            timer += Time.deltaTime;
            if (circularProgressBar != null) circularProgressBar.fillAmount = timer / durasi;
            yield return null;
        }

        if (circularProgressBar != null) circularProgressBar.fillAmount = 1f;
        yield return new WaitForSeconds(0.3f);
        if (canvasProgressBar != null) canvasProgressBar.SetActive(false);

        // 7. Poin
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(jumlahPoin);
            Debug.Log("[Adegan L2-S3] Penelitian selesai! Skor bertambah +" + jumlahPoin);
        }
        else
        {
            Debug.LogWarning("[Adegan L2-S3] ScoreManager.Instance tidak ditemukan di Scene!");
        }

        // 8. Box tutorial kedua (setelah bar hijau selesai). Sekali saja kalau Tutorial Bar Sekali Saja dicentang
        if (pertamaKali || !tutorialBarSekaliSaja)
        {
            if (boxTutorialSetelahBar == null || boxTutorialSetelahBar.Length == 0)
                Debug.LogWarning("[Adegan L2-S3] Box Tutorial Setelah Bar masih kosong di Inspector, dilewati.");
            else
                yield return StartCoroutine(TampilkanTutorial(boxTutorialSetelahBar));
        }

        // 9. Reward (muncul sendiri, lalu hilang sendiri)
        if (indexReward >= 0 && RewardManager.Instance != null)
        {
            yield return StartCoroutine(RewardManager.Instance.RewardRoutine(indexReward));
        }

        // 10. Energi berkurang, lalu cek apakah habis
        if (energyBar != null)
        {
            energyBar.DecreaseEnergy(biayaEnergi);
            energyBar.CekEnergiHabis();
        }

        // 11. Cooldown (bar bulat + mesin redup), lalu MC dibebaskan. Dilewati kalau level sudah berganti saat kegiatan berjalan
        if (bisaDiulang && !cooldownDibatalkan) MulaiCooldown();
        cooldownDibatalkan = false;

        BebaskanMC();
        sedangKegiatan = false;

        // Event untuk scene berikutnya hanya dipanggil sekali (pengerjaan pertama)
        if (pertamaKali)
        {
            saatAdeganSelesai.Invoke();
            Debug.Log("[Adegan L2-S3] Scene 3 Mengikuti penelitian selesai.");
        }
        else
        {
            Debug.Log("[Adegan L2-S3] Aktivitas penelitian ulang selesai.");
        }
    }

    // Ikon E hanya muncul saat MC berada dalam "Jarak Interaksi" dari mesin dan mesin tidak sedang cooldown.
    // Tekan E di jarak itu untuk lanjut. Selama cooldown, E hanya memunculkan teks "istirahat".
    private IEnumerator TungguInteraksiMesin(bool tampilkanPanah)
    {
        Transform acuan = AcuanMesin();
        if (acuan == null)
            Debug.LogWarning("[Adegan L2-S3] Titik Mesin dan Ikon E kosong, E bisa ditekan di mana saja.");

        Transform pemain = null;

        while (true)
        {
            if (pemain == null || !pemain.gameObject.activeInHierarchy)
            {
                GameObject g = GameObject.FindGameObjectWithTag(tagPemain);
                pemain = (g != null) ? g.transform : null;
            }

            bool levelCocok = !hanyaDiLevelTertentu || DaftarMisi.levelAktif == levelMesin;
            bool dekat = levelCocok && ((acuan == null) || (pemain != null && Vector2.Distance(acuan.position, pemain.position) <= jarakInteraksi));
            bool sedangCooldown = Time.time < cooldownSelesaiPada;

            // Ikon E: hanya saat dekat dan tidak cooldown
            bool ikonTampil = dekat && !sedangCooldown;
            if (ikonE != null && ikonE.activeSelf != ikonTampil) ikonE.SetActive(ikonTampil);

            // Panah ke mesin: tampil selama MC masih jauh, hilang saat MC mendekat (saat ikon E muncul)
            bool panahTampil = tampilkanPanah && levelCocok && !dekat;
            if (panahKeMesin != null && panahKeMesin.activeSelf != panahTampil) panahKeMesin.SetActive(panahTampil);

            if (dekat && Input.GetKeyDown(tombolInteraksi))
            {
                if (!sedangCooldown) break;

                // Selama cooldown: E tidak memulai kegiatan, hanya memunculkan teks istirahat
                if (teksIstirahat != null)
                {
                    teksIstirahat.SetActive(true);
                    teksSembunyiPada = Time.time + lamaTeksIstirahat;
                }
            }

            yield return null;
        }

        if (ikonE != null) ikonE.SetActive(false);
        if (panahKeMesin != null) panahKeMesin.SetActive(false);
    }

    // Dipanggil saat level 3 dimulai (event "Saat Masuk Level 3" di PopupLevel2Selesai):
    // cooldown mesin dari level 2 diputus, mesin langsung siap dipakai (bar hilang, mesin terang)
    public void ResetCooldown()
    {
        // Kegiatan sedang berjalan: biarkan selesai, tapi cooldown tidak dimulai setelahnya
        if (sedangKegiatan)
        {
            cooldownDibatalkan = true;
            return;
        }

        cooldownAktif = false;
        cooldownSelesaiPada = 0f;

        if (barCooldownBulat != null) barCooldownBulat.SetActive(false);
        if (teksIstirahat != null) teksIstirahat.SetActive(false);
        RedupkanMesin(false);

        Debug.Log("[Adegan L2-S3] Cooldown mesin penelitian diputus, mesin siap dipakai.");
    }

    // ---------- Cooldown ----------
    private void MulaiCooldown()
    {
        cooldownSelesaiPada = Time.time + durasiCooldown;
        cooldownAktif = true;

        if (barCooldownBulat == null || isiBarCooldown == null)
            Debug.LogWarning("[Adegan L2-S3] Bar Cooldown Bulat atau Isi Bar Cooldown belum diisi di Inspector, jadi bar tidak tampil.");

        if (isiBarCooldown != null) isiBarCooldown.fillAmount = 0f;
        if (barCooldownBulat != null) barCooldownBulat.SetActive(true);

        // Mesin meredup selama cooldown
        RedupkanMesin(true);
    }

    private void SelesaiCooldown()
    {
        cooldownAktif = false;
        if (barCooldownBulat != null) barCooldownBulat.SetActive(false);

        // Mesin terang lagi, siap dipakai
        RedupkanMesin(false);
        Debug.Log("[Adegan L2-S3] Cooldown selesai, mesin penelitian siap dipakai lagi.");
    }

    private void RedupkanMesin(bool redup)
    {
        if (spriteMesinRedup != null)
        {
            for (int i = 0; i < spriteMesinRedup.Length; i++)
            {
                if (spriteMesinRedup[i] == null) continue;

                spriteMesinRedup[i].color = redup
                    ? warnaCooldown
                    : ((warnaAsli != null && i < warnaAsli.Length) ? warnaAsli[i] : Color.white);
            }
        }

        if (bayanganMesin != null) bayanganMesin.SetActive(redup);
    }

    // Box tutorial: game berhenti (opsional) dan layar digelapkan selama box tampil
    private IEnumerator TampilkanTutorial(GameObject[] daftar)
    {
        if (daftar == null || daftar.Length == 0) yield break;

        if (hentikanWaktuSaatTutorial) Time.timeScale = 0f;

        // Overlay dinyalakan per box di TampilkanBoxBerurutan, supaya box selalu tampil di ATAS overlay
        yield return StartCoroutine(TampilkanBoxBerurutan(daftar, overlayHitam));

        if (overlayHitam != null) overlayHitam.SetActive(false);

        if (hentikanWaktuSaatTutorial) Time.timeScale = 1f;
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

            if (!box.activeInHierarchy)
                Debug.LogWarning("[Adegan L2-S3] Box '" + box.name + "' sudah diaktifkan tapi induknya (Canvas) nonaktif, jadi tidak tampil. Aktifkan induknya di Hierarchy.");

            // Jeda singkat (waktu nyata) supaya tombol yang masih tertekan tidak langsung menutup box
            yield return new WaitForSecondsRealtime(0.25f);

            while (!(Input.GetKeyDown(tombolLanjutBox) || (bolehKlikMouse && Input.GetMouseButtonDown(0))))
                yield return null;

            box.SetActive(false);
        }
    }

    // Menahan pergerakan MC (sama seperti di LaptopInteraction)
    private void KunciPemain(bool kunci)
    {
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm == null) return;

        if (kunci && pm.animator != null && pm.animator.enabled)
        {
            pm.animator.SetBool("IsMoving", false);
            pm.animator.SetFloat("MoveX", 0f);
            pm.animator.SetFloat("MoveY", 0f);
        }

        pm.enabled = !kunci;
    }

    // MC bebas bergerak dan berdiri lagi
    private void BebaskanMC()
    {
        KunciPemain(false);
        if (kursiPeneliti != null) kursiPeneliti.TerkunciEksternal = false;
    }
}