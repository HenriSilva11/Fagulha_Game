using System.Collections.Generic;
using UnityEngine;

public class Game : MonoBehaviour
{
    // # chão  H escada  C cristal  ^ espinho  E inimigo  P início  D porta
    float trocaInicio = -9; System.Action noMeio; string legenda;

    void Transicao(string texto, System.Action acao)
    {
        legenda = texto; noMeio = acao; trocaInicio = Time.time; rb.simulated = false;
    }

    // chamado com a tela coberta
    void Reposicionar()
    {
        rb.simulated = false;
        rb.transform.position = inicio;
        cam.transform.position = new Vector3(Mathf.Max(inicio.x, 7), 3, -10);
    }

    static readonly string[][] Fases = {
        new[] {
        "                                    ",
        "                                    ",
        "                                    ",
        "                    C               ",
        "          C                   C     ",
        "                 C ###              ",
        "  P   C      K #######        ^   D ",
        "##########  #############  #########" },
        new[] {
        "                                      ",
        "           C                          ",
        "        H C  E                        ",
        "        H######                       ",
        "        H######       C           C   ",
        "        H######### K                D ",
        " P   E  H############      E    ######",
        "#####################   ######  ######" },
        new[] {
        "                                          ",
        "                    C                     ",
        "              H C         C               ",
        "              H####    K                  ",
        "       C      H####   ###                 ",
        "              H####   ###   ###         D ",
        " P ^       E  H####   ###   ###   E  ^####",
        "######   ##########   ###   ##############" }
    };

    class Inimigo { public Transform t; public float dir = 1; }
    readonly List<Transform> cristais = new List<Transform>();
    readonly List<Inimigo> inimigos = new List<Inimigo>();
    string[] mapa; GameObject nivel; Rigidbody2D rb; Collider2D col; Animator anim; SpriteRenderer sr;
    Vector2 inicio, porta, checkpoint; SpriteRenderer bandeira; float imune, coiote, pedido, avisoAte, puloItem, tremeVida; AudioSource sfx; Camera cam;
    AudioClip somPulo, somItem, somDano, somInimigo, somPorta, somCheck;
    int fase, vidas, pontos, itens; bool fim;

    [RuntimeInitializeOnLoadMethod]
    static void Iniciar() { new GameObject("Game").AddComponent<Game>(); }

    void Start()
    {
        cam = Camera.main;
        cam.orthographic = true; cam.orthographicSize = 5;
        cam.backgroundColor = new Color(.53f, .81f, .98f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        sfx = gameObject.AddComponent<AudioSource>();
        somPulo = Tom(300, 600, .15f); somItem = Tom(900, 1400, .12f);
        somDano = Tom(300, 80, .35f); somInimigo = Tom(500, 150, .15f); somPorta = Notas(.12f, .3f, 523, 659, 784, 1047);
        somCheck = Notas(.1f, .3f, 784, 1175);
        Enfeite("sol", -6.5f, 3.2f, 1);
        Enfeite("nuvem", -2, 2.6f, .8f); Enfeite("nuvem", 4, 3.4f, 1); Enfeite("nuvem", 8, 1.8f, .7f);
        for (int i = -1; i <= 1; i++) Enfeite("colinas", i * 15, -2.2f, 4, -20);
        var musica = gameObject.AddComponent<AudioSource>();
        musica.clip = Musica(); musica.loop = true; musica.volume = .25f; musica.Play();
        Novo();
    }

    void Novo() { fase = 0; vidas = 3; pontos = 0; itens = 0; fim = false; Carregar(); }

    static Sprite Arte(string nome) => Resources.Load<Sprite>("Art/" + nome);

    GameObject Criar(string nome, Vector2 p)
    {
        var o = new GameObject(nome);
        o.transform.SetParent(nivel.transform); o.transform.position = p;
        o.AddComponent<SpriteRenderer>().sprite = Arte(nome);
        return o;
    }

    GameObject Personagem(string controlador, Vector2 p, int ordem)
    {
        var o = new GameObject(controlador);
        o.transform.SetParent(nivel.transform); o.transform.position = p;
        o.AddComponent<SpriteRenderer>().sortingOrder = ordem;
        o.AddComponent<Animator>().runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(controlador);
        return o;
    }

    void Carregar()
    {
        if (nivel) { nivel.SetActive(false); Destroy(nivel); }
        nivel = new GameObject("Fase"); cristais.Clear(); inimigos.Clear();
        mapa = Fases[fase];
        for (int l = 0; l < mapa.Length; l++)
        for (int x = 0; x < mapa[l].Length; x++)
        {
            var p = new Vector2(x, mapa.Length - 1 - l);
            switch (mapa[l][x])
            {
                case '#': Criar(Tile(p + Vector2.up) == '#' ? "terra" : "chao", p).AddComponent<BoxCollider2D>(); break;
                case 'H': Criar("escada", p); break;
                case 'C': cristais.Add(Criar("cristal", p).transform); break;
                case '^': Criar("espinho", p); break;
                case 'E': inimigos.Add(new Inimigo { t = Personagem("enemy", p, 1).transform }); break;
                case 'D': porta = p; Criar("porta", p + Vector2.up * .5f); break;
                case 'K': checkpoint = p; bandeira = Criar("bandeira_off", p).GetComponent<SpriteRenderer>(); break;
                case 'P': inicio = p; break;
            }
        }
        int largura = mapa[0].Length;
        for (int x = 0; x < largura; x++)
        {
            // terra abaixo da tela, para o chão não parecer flutuar
            if (Tile(new Vector2(x, 0)) == '#') for (int y = -1; y >= -4; y--) Criar("terra", new Vector2(x, y));
            if (x % 5 == 2 && Tile(new Vector2(x, 0)) == '#' && Tile(new Vector2(x, 1)) == ' ')
                Criar("flor", new Vector2(x, 1)).GetComponent<SpriteRenderer>().sortingOrder = -1;
        }
        // barrancos nas duas pontas da fase
        for (int i = 1; i <= 10; i++)
            foreach (int x in new[] { -i, largura - 1 + i })
                for (int y = -4; y <= 5; y++)
                    if (x < 0 || y <= 1) Criar(y == (x < 0 ? 5 : 1) ? "chao" : "terra", new Vector2(x, y)).AddComponent<BoxCollider2D>();
        avisoAte = Time.time + 2.5f;
        var j = Personagem("player", inicio, 2);
        sr = j.GetComponent<SpriteRenderer>(); anim = j.GetComponent<Animator>();
        rb = j.AddComponent<Rigidbody2D>(); rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var c = j.AddComponent<CapsuleCollider2D>(); c.size = new Vector2(.7f, .95f);
        c.sharedMaterial = new PhysicsMaterial2D { friction = 0 }; col = c;
    }

    char Tile(Vector2 p)
    {
        int x = Mathf.RoundToInt(p.x), l = mapa.Length - 1 - Mathf.RoundToInt(p.y);
        return l >= 0 && l < mapa.Length && x >= 0 && x < mapa[l].Length ? mapa[l][x] : ' ';
    }

    void Update()
    {
        if (fim) { if (Input.GetKeyDown(KeyCode.R)) Novo(); return; }
        float t = Time.time - trocaInicio;
        if (t < 1.2f)
        {
            if (t >= .6f && noMeio != null) { var acao = noMeio; noMeio = null; acao(); }
            return;
        }
        if (!rb.simulated) { rb.simulated = true; rb.linearVelocity = Vector2.zero; pedido = 0; return; }
        Vector2 p = rb.position;
        float h = Input.GetAxisRaw("Horizontal"), v = Input.GetAxisRaw("Vertical");
        float vel = Input.GetKey(KeyCode.LeftShift) ? 7 : 4;
        bool chao = false;
        foreach (var c in Physics2D.OverlapBoxAll(p + Vector2.down * .5f, new Vector2(.5f, .1f), 0))
            if (c != col) chao = true;
        bool escada = Tile(p) == 'H' || Tile(p + Vector2.down * .45f) == 'H';
        rb.gravityScale = escada ? 0 : 3;
        float vy = escada ? v * 3.5f : rb.linearVelocity.y;
        // tolerância ao sair da borda e ao apertar antes de tocar o chão
        coiote = (chao && rb.linearVelocity.y <= .1f) || escada ? .1f : coiote - Time.deltaTime;
        pedido = Input.GetButtonDown("Jump") ? .12f : pedido - Time.deltaTime;
        if (pedido > 0 && coiote > 0) { vy = 12; pedido = coiote = 0; sfx.PlayOneShot(somPulo); }
        if (Input.GetButtonUp("Jump") && vy > 0) vy *= .5f; // toque curto, pulo baixo
        float vx = Mathf.MoveTowards(rb.linearVelocity.x, h * vel, (chao ? 45 : 30) * Time.deltaTime);
        rb.linearVelocity = new Vector2(vx, vy);
        if (h != 0) sr.flipX = h < 0;
        string estado = escada && !chao ? "climb" : !chao ? "jump" : h == 0 ? "idle" : vel > 4 ? "run" : "walk";
        if (anim.runtimeAnimatorController) anim.Play(estado);
        anim.speed = estado == "climb" && v == 0 ? 0 : 1;

        if (bandeira && inicio != checkpoint && Vector2.Distance(p, checkpoint) < .8f)
        {
            inicio = checkpoint; bandeira.sprite = Arte("bandeira_on"); sfx.PlayOneShot(somCheck);
        }

        for (int i = cristais.Count - 1; i >= 0; i--)
        {
            cristais[i].localScale = Vector3.one * (1 + .1f * Mathf.Sin(Time.time * 5 + i));
            if (Vector2.Distance(p, cristais[i].position) < .6f)
            {
                Destroy(cristais[i].gameObject); cristais.RemoveAt(i);
                itens++; pontos += 100; puloItem = Time.time + .3f; sfx.PlayOneShot(somItem);
            }
        }

        for (int i = inimigos.Count - 1; i >= 0; i--)
        {
            var e = inimigos[i]; Vector2 q = e.t.position;
            Vector2 frente = q + Vector2.right * e.dir * .55f;
            if (Tile(frente) == '#' || Tile(frente + Vector2.down) != '#') e.dir = -e.dir;
            e.t.GetComponent<SpriteRenderer>().flipX = e.dir < 0;
            e.t.position = q + Vector2.right * e.dir * (1 + fase * .5f) * Time.deltaTime;
            if (Vector2.Distance(p, e.t.position) > .75f) continue;
            if (rb.linearVelocity.y < -.5f && p.y > q.y + .3f)
            {
                Destroy(e.t.gameObject); inimigos.RemoveAt(i); pontos += 200;
                rb.linearVelocity = new Vector2(h * vel, 8); sfx.PlayOneShot(somInimigo);
            }
            else if (Time.time > imune) { Dano(); return; }
        }

        if (p.y < -4 || Tile(p + Vector2.down * .3f) == '^') { Dano(); return; }
        if (Vector2.Distance(p, porta) < .7f)
        {
            sfx.PlayOneShot(somPorta); pontos += 500;
            if (fase == Fases.Length - 1) Acabar();
            else Transicao($"FASE {fase + 2}", () => { fase++; Carregar(); Reposicionar(); });
        }
    }

    void LateUpdate()
    {
        if (!rb) return;
        var alvo = new Vector3(Mathf.Max(rb.transform.position.x, 7), 3, -10);
        cam.transform.position = Vector3.Lerp(cam.transform.position, alvo, 1 - Mathf.Exp(-8 * Time.deltaTime));
    }

    void Dano()
    {
        sfx.PlayOneShot(somDano); imune = Time.time + 1.5f; tremeVida = Time.time + .5f;
        if (--vidas <= 0) Acabar();
        else Transicao(inicio == checkpoint && bandeira ? "Voltando ao checkpoint" : "Tente de novo!", Reposicionar);
    }

    void Acabar() { fim = true; rb.simulated = false; }

    static readonly Color Escuro = new Color(.1f, .08f, .2f);

    static void Caixa(Rect r, Color c)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 18);
    }

    static void Painel(Rect r, Color c)
    {
        Caixa(new Rect(r.x, r.y + 6, r.width, r.height), new Color(0, 0, 0, .25f));
        Caixa(r, Escuro);
        Caixa(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), c);
    }

    static void Texto(Rect r, string texto, int tam)
    {
        var st = new GUIStyle(GUI.skin.label) { fontSize = tam, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        st.normal.textColor = Escuro;
        for (int x = -2; x <= 2; x += 2)
            for (int y = -2; y <= 2; y += 2)
                GUI.Label(new Rect(r.x + x, r.y + y, r.width, r.height), texto, st);
        st.normal.textColor = Color.white;
        GUI.Label(r, texto, st);
    }

    void OnGUI()
    {
        float k = Screen.height / 720f, largura = Screen.width / k;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));

        float treme = Time.time < tremeVida ? Mathf.Sin(Time.time * 60) * 6 : 0;
        Painel(new Rect(16 + treme, 14, 180, 64), new Color(1, .55f, .6f));
        for (int i = 0; i < 3; i++)
        {
            GUI.color = i < vidas ? Color.white : new Color(.2f, .2f, .2f, .5f);
            GUI.DrawTexture(new Rect(30 + i * 52 + treme, 24, 44, 44), Arte("coracao").texture);
        }
        GUI.color = Color.white;

        float z = Time.time < puloItem ? 12 : 0;
        Painel(new Rect(212, 14, 140, 64), new Color(.75f, .55f, 1));
        GUI.DrawTexture(new Rect(226 - z / 2, 24 - z / 2, 44 + z, 44 + z), Arte("cristal").texture);
        Texto(new Rect(272, 14, 70, 64), "x" + itens, 30 + (int)z);

        Painel(new Rect(largura - 216, 14, 200, 64), new Color(1, .8f, .25f));
        Texto(new Rect(largura - 216, 14, 200, 64), pontos.ToString("00000"), 34);

        Painel(new Rect(largura / 2 - 80, 14, 160, 50), new Color(.45f, .8f, .35f));
        Texto(new Rect(largura / 2 - 80, 14, 160, 50), $"FASE {fase + 1}/3", 24);

        if (Time.time < avisoAte && !fim)
        {
            Painel(new Rect(largura / 2 - 320, 640, 640, 56), new Color(.4f, .7f, 1));
            Texto(new Rect(largura / 2 - 320, 640, 640, 56), "Setas: mover   Shift: correr   Espaço: pular", 22);
        }

        if (fim)
        {
            Painel(new Rect(largura / 2 - 260, 260, 520, 180), vidas > 0 ? new Color(1, .75f, .25f) : new Color(.9f, .4f, .45f));
            Texto(new Rect(largura / 2 - 260, 280, 520, 70), vidas > 0 ? "VOCÊ VENCEU!" : "FIM DE JOGO", 46);
            Texto(new Rect(largura / 2 - 260, 360, 520, 50), $"{pontos} pontos  -  R para jogar de novo", 24);
        }

        float t = Time.time - trocaInicio;
        if (t < 1.2f)
        {
            float fecha = Mathf.SmoothStep(0, 1, (.6f - Mathf.Abs(t - .6f)) / .4f);
            float meia = largura / 2 * fecha;
            GUI.color = Escuro;
            GUI.DrawTexture(new Rect(0, 0, meia, 720), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(largura - meia, 0, meia + 1, 720), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (fecha > .95f) Texto(new Rect(0, 320, largura, 80), legenda, 48);
        }
    }

    static AudioClip Tom(float de, float ate, float dur)
    {
        var d = new float[(int)(44100 * dur)];
        float fasor = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float k = (float)i / d.Length;
            fasor += 2 * Mathf.PI * Mathf.Lerp(de, ate, k) / 44100;
            d[i] = Mathf.Sin(fasor) * .3f * (1 - k);
        }
        var c = AudioClip.Create("tom", d.Length, 1, 44100, false); c.SetData(d, 0); return c;
    }

    void Enfeite(string nome, float x, float y, float escala, int ordem = -10)
    {
        var o = new GameObject(nome);
        o.transform.SetParent(cam.transform);
        o.transform.localPosition = new Vector3(x, y, 20);
        o.transform.localScale = Vector3.one * escala;
        var r = o.AddComponent<SpriteRenderer>(); r.sprite = Arte(nome); r.sortingOrder = ordem;
    }

    static AudioClip Notas(float tempo, float volume, params float[] notas)
    {
        int n = (int)(44100 * tempo);
        var d = new float[n * notas.Length];
        for (int i = 0; i < d.Length; i++)
        {
            float k = (float)(i % n) / n;
            d[i] = Mathf.Sin(2 * Mathf.PI * notas[i / n] * (i % n) / 44100f) * volume * Mathf.Min(1, k * 20) * (1 - k);
        }
        var c = AudioClip.Create("notas", d.Length, 1, 44100, false); c.SetData(d, 0); return c;
    }

    static AudioClip Musica() => Notas(.25f, .3f,
        523, 659, 784, 659, 880, 784, 659, 587,
        523, 659, 784, 1047, 880, 784, 587, 523);
}