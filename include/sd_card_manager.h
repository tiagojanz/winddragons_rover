#pragma once

#include <Arduino.h>
#include <FS.h>
#include <SD.h>
#include <SPI.h>
#include <vector>
#include "config_common.h"
#include <sd_diskio.h>
extern "C" {
#include <ff.h>
#include <diskio.h>
#include <esp_task_wdt.h>
}

/**
 * SDCardManager - Driver e Utilitário de Sistema de Ficheiros para MicroSD
 * 
 * Especialmente desenhado para a placa Waveshare/Lafvin ESP32-C6 com LCD 1.47" ST7789.
 * O barramento SPI (SCLK=7, MOSI=6, MISO=5) é partilhado entre o ecrã LCD (CS=14)
 * e o slot de cartão MicroSD TF onboard (CS=4).
 */
class SDCardManager {
public:
    SDCardManager() 
        : _initialized(false), _csPin(PIN_SD_CS), _spiBus(&SPI), _frequency(8000000),
          _cardType(CARD_NONE), _cardSizeMB(0), _totalBytes(0), _usedBytes(0),
          _freeBytes(0) {}

    /**
     * Inicializa a comunicação com o cartão MicroSD.
     * @param csPin Pino de Chip Select (padrão: PIN_SD_CS = 4)
     * @param spiBus Instância SPI partilhada (padrão: SPI)
     * @param frequency Frequência do barramento SPI (padrão: 8MHz com fallback para 4MHz)
     * @return true se montado com sucesso e cartão válido detectado
     */
    bool begin(uint8_t csPin = PIN_SD_CS, SPIClass &spiBus = SPI, uint32_t frequency = 8000000) {
        _csPin = csPin;
        _spiBus = &spiBus;
        _frequency = frequency;

        // Limpar qualquer montagem anterior antes de reconfigurar pinos e barramento
        SD.end();

        // 1. Assegurar estados de CS para prevenir colisões no barramento SPI partilhado
        pinMode(PIN_LCD_CS, OUTPUT);
        digitalWrite(PIN_LCD_CS, HIGH); // Deselecionar LCD

        pinMode(_csPin, OUTPUT);
        digitalWrite(_csPin, HIGH);     // Deselecionar SD Card

        // 2. Garantir que o barramento SPI partilhado tem os pinos corretos configurados
        spiBus.begin(PIN_SD_SCLK, PIN_SD_MISO, PIN_SD_MOSI, -1);
        releaseBusClock(spiBus);

        // 3. Tentar montar o cartão SD na frequência pedida (suporta até 16 ficheiros abertos)
        if (!SD.begin(_csPin, spiBus, frequency, "/sd", 16)) {
            // Tentativa de fallback para 4MHz (compatibilidade com cartões mais antigos / cabos)
            if (frequency > 4000000) {
                SD.end();
                releaseBusClock(spiBus);
                if (!SD.begin(_csPin, spiBus, 4000000, "/sd", 16)) {
                    _initialized = false;
                    _cardType = CARD_NONE;
                    // Deixa CS em HIGH
                    digitalWrite(_csPin, HIGH);
                    return false;
                }
                _frequency = 4000000;
            } else {
                _initialized = false;
                _cardType = CARD_NONE;
                digitalWrite(_csPin, HIGH);
                return false;
            }
        }

        // 4. Identificar tipo de cartão
        _cardType = SD.cardType();
        if (_cardType == CARD_NONE) {
            _initialized = false;
            SD.end();
            digitalWrite(_csPin, HIGH);
            return false;
        }

        _initialized = true;
        digitalWrite(_csPin, HIGH); // Manter CS em repouso
        refreshStorageInfo();
        return true;
    }

    /**
     * Garante que o LCD está deselecionado antes de qualquer operação no cartão MicroSD.
     * Evita chamar pinMode(_csPin, OUTPUT) repetidamente após SD.begin() para não
     * perturbar o registo SD_SS do Peripheral Manager (periman) do Arduino-ESP32 3.x.
     */
    inline void prepareBus() {
        digitalWrite(PIN_LCD_CS, HIGH); // Garante que o LCD não escuta o barramento
    }

    /**
     * Envia pulsos de clock no SPI com todos os CS em HIGH para libertar MISO/estado do cartão.
     */
    void releaseBusClock(SPIClass &spiBus = SPI) {
        digitalWrite(PIN_LCD_CS, HIGH);
        digitalWrite(_csPin, HIGH);
        spiBus.beginTransaction(SPISettings(400000, MSBFIRST, SPI_MODE0));
        for (int i = 0; i < 16; ++i) {
            spiBus.transfer(0xFF);
        }
        spiBus.endTransaction();
    }

    /**
     * Desmonta e remonta o cartão MicroSD na frequência indicada.
     */
    bool remount(uint32_t frequency = 4000000) {
        end();
        SD.end();
        SPIClass &bus = _spiBus ? *_spiBus : SPI;
        return begin(_csPin, bus, frequency);
    }

    /**
     * Atualiza as informações de espaço em disco em cache
     */
    void refreshStorageInfo() {
        if (!_initialized) return;
        prepareBus();
        _cardSizeMB = SD.cardSize() / (1024ULL * 1024ULL);
        _totalBytes = SD.totalBytes();
        _usedBytes = SD.usedBytes();
        _freeBytes = (_totalBytes > _usedBytes) ? (_totalBytes - _usedBytes) : 0;
        digitalWrite(_csPin, HIGH);
    }

    /**
     * Desmonta e liberta o cartão MicroSD
     */
    void end() {
        if (_initialized) {
            SD.end();
            _initialized = false;
            _cardType = CARD_NONE;
            _cardSizeMB = 0;
            _totalBytes = 0;
            _usedBytes = 0;
            _freeBytes = 0;
            digitalWrite(_csPin, HIGH);
        }
    }

    /**
     * Verifica se o cartão SD foi inicializado e está acessível
     */
    bool isReady() const {
        return _initialized && (_cardType != CARD_NONE);
    }

    /**
     * Retorna o tipo de cartão SD detectado
     */
    uint8_t getCardType() const {
        return _cardType;
    }

    /**
     * Retorna a descrição amigável do tipo de cartão
     */
    static const char* cardTypeToStr(uint8_t cardType) {
        switch (cardType) {
            case CARD_MMC:     return "MMC";
            case CARD_SD:      return "SDSC";
            case CARD_SDHC:    return "SDHC / SDXC";
            case CARD_UNKNOWN: return "DESCONHECIDO";
            case CARD_NONE:
            default:           return "NENHUM";
        }
    }

    const char* getCardTypeStr() const {
        return cardTypeToStr(_cardType);
    }

    struct SDProbeInfo {
        bool cardPresent = false;
        bool mounted = false;
        uint8_t cardType = CARD_NONE;
        uint64_t cardSizeMB = 0;
        uint64_t totalBytes = 0;
        uint64_t freeBytes = 0;
    };

    /**
     * Deteta fisicamente o cartão SD e verifica se tem sistema de ficheiros válido.
     * Distingue cartão ausente, cartão presente não formatado, e cartão montado em FAT32.
     */
    bool probeCard(SDProbeInfo &info, bool forceReprobe = false,
                   SPIClass &spiBus = SPI, uint32_t frequency = 8000000) {
        info = SDProbeInfo();

        if (forceReprobe) {
            end();
            SD.end();
        }

        if (_initialized) {
            refreshStorageInfo();
            info.cardPresent = true;
            info.mounted = true;
            info.cardType = _cardType;
            info.cardSizeMB = _cardSizeMB;
            info.totalBytes = _totalBytes;
            info.freeBytes = _freeBytes;
            return true;
        }

        if (begin(_csPin, spiBus, frequency)) {
            info.cardPresent = true;
            info.mounted = true;
            info.cardType = _cardType;
            info.cardSizeMB = _cardSizeMB;
            info.totalBytes = _totalBytes;
            info.freeBytes = _freeBytes;
            return true;
        }

        // Cartão pode estar inserido sem tabela FAT válida (ex: exFAT ou bruto)
        SD.end();
        pinMode(PIN_LCD_CS, OUTPUT);
        digitalWrite(PIN_LCD_CS, HIGH);
        pinMode(_csPin, OUTPUT);
        digitalWrite(_csPin, HIGH);
        spiBus.begin(PIN_SD_SCLK, PIN_SD_MISO, PIN_SD_MOSI, -1);

        uint8_t pdrv = sdcard_init(_csPin, &spiBus, 4000000);
        if (pdrv != 0xFF) {
            DSTATUS st = disk_initialize(pdrv);
            sdcard_type_t ctype = sdcard_type(pdrv);
            uint32_t sectors = sdcard_num_sectors(pdrv);
            uint32_t secSize = sdcard_sector_size(pdrv);
            sdcard_uninit(pdrv);
            digitalWrite(_csPin, HIGH);

            if (!(st & STA_NOINIT) && ctype != CARD_NONE && sectors > 0) {
                info.cardPresent = true;
                info.mounted = false;
                info.cardType = ctype;
                info.cardSizeMB = ((uint64_t)sectors * (uint64_t)(secSize > 0 ? secSize : 512)) / (1024ULL * 1024ULL);
                return true;
            }
        }

        digitalWrite(_csPin, HIGH);
        return false;
    }

    /**
     * Formata o cartão MicroSD em FAT32 (MBR + FAT32 via FatFs f_mkfs) e remonta-o.
     * Funciona em cartões não formatados, exFAT ou já formatados em FAT.
     */
    bool formatCard(String *outErr = nullptr, SPIClass &spiBus = SPI, uint32_t frequency = 8000000) {
        auto setErr = [&](const String &msg) {
            if (outErr) *outErr = msg;
        };

        end();
        SD.end();

        pinMode(PIN_LCD_CS, OUTPUT);
        digitalWrite(PIN_LCD_CS, HIGH);
        pinMode(_csPin, OUTPUT);
        digitalWrite(_csPin, HIGH);
        spiBus.begin(PIN_SD_SCLK, PIN_SD_MISO, PIN_SD_MOSI, -1);

        uint32_t freqs[2] = {frequency, 4000000};
        uint8_t attempts = (frequency > 4000000) ? 2 : 1;
        bool mkfsOk = false;

        for (uint8_t attempt = 0; attempt < attempts; ++attempt) {
            uint32_t tryFreq = freqs[attempt];
            uint8_t pdrv = sdcard_init(_csPin, &spiBus, tryFreq);
            if (pdrv == 0xFF) {
                digitalWrite(_csPin, HIGH);
                setErr("Erro interno pdrv");
                return false;
            }

            DSTATUS st = disk_initialize(pdrv);
            sdcard_type_t ctype = sdcard_type(pdrv);
            uint32_t sectors = sdcard_num_sectors(pdrv);
            if ((st & STA_NOINIT) || ctype == CARD_NONE || sectors == 0) {
                sdcard_uninit(pdrv);
                digitalWrite(_csPin, HIGH);
                if (attempt + 1 < attempts) {
                    continue;
                }
                setErr("Cartao SD nao detetado");
                return false;
            }

            const size_t workLen = (FF_MAX_SS > 4096) ? FF_MAX_SS : 4096;
            BYTE *work = (BYTE *)malloc(workLen);
            if (!work) {
                sdcard_uninit(pdrv);
                digitalWrite(_csPin, HIGH);
                setErr("Sem memoria RAM");
                return false;
            }

            uint64_t cardMB = ((uint64_t)sectors * 512ULL) / (1024ULL * 1024ULL);
            MKFS_PARM opt = {};
            opt.fmt = (BYTE)FM_ANY; // MBR + FAT32 (>=512MB) ou FAT16 (<512MB)
            opt.n_fat = 2;
            opt.align = 0;
            opt.n_root = 0;
            opt.au_size = (cardMB > 32768ULL) ? 65536 : ((cardMB >= 4096ULL) ? 32768 : 0);

            // Relaxar TWDT durante f_mkfs (pode demorar vários segundos em cartões grandes)
            esp_task_wdt_config_t wdtRelax = {
                .timeout_ms = 60000,
                .idle_core_mask = 0,
                .trigger_panic = false
            };
            bool wdtRelaxed = (esp_task_wdt_reconfigure(&wdtRelax) == ESP_OK);

            char drv[3] = {(char)('0' + pdrv), ':', 0};
            FRESULT res = f_mkfs(drv, &opt, work, workLen);
            if ((res == FR_MKFS_ABORTED || res == FR_INVALID_PARAMETER) && opt.au_size != 0) {
                opt.au_size = 0;
                res = f_mkfs(drv, &opt, work, workLen);
            }

            if (wdtRelaxed) {
#ifdef CONFIG_ESP_TASK_WDT_TIMEOUT_S
                uint32_t origWdtMs = (uint32_t)CONFIG_ESP_TASK_WDT_TIMEOUT_S * 1000UL;
#else
                uint32_t origWdtMs = 5000UL;
#endif
                esp_task_wdt_config_t wdtRestore = {
                    .timeout_ms = origWdtMs,
                    .idle_core_mask = (1UL << 0),
                    .trigger_panic = true
                };
                esp_task_wdt_reconfigure(&wdtRestore);
            }

            free(work);
            sdcard_uninit(pdrv);
            digitalWrite(_csPin, HIGH);

            if (res == FR_OK) {
                mkfsOk = true;
                break;
            }
            if (res == FR_DISK_ERR && (attempt + 1 < attempts)) {
                continue;
            }
            if (res == FR_WRITE_PROTECTED) {
                setErr("Cartao protegido escrita");
            } else {
                setErr("Erro formatacao FAT32 (" + String((int)res) + ")");
            }
            return false;
        }

        if (!mkfsOk) {
            setErr("Falha ao formatar SD");
            return false;
        }

        if (!begin(_csPin, spiBus, frequency)) {
            setErr("Formatado mas falhou montar");
            return false;
        }
        return true;
    }

    /**
     * Tamanho total do cartão em Megabytes (MB)
     */
    uint64_t getCardSizeMB() const {
        return _initialized ? _cardSizeMB : 0;
    }

    /**
     * Total de bytes da partição FAT formatada
     */
    uint64_t getTotalBytes() const {
        return _initialized ? _totalBytes : 0;
    }

    /**
     * Bytes ocupados na partição
     */
    uint64_t getUsedBytes() const {
        return _initialized ? _usedBytes : 0;
    }

    /**
     * Bytes livres na partição
     */
    uint64_t getFreeBytes() const {
        return _initialized ? _freeBytes : 0;
    }

    /**
     * Verifica se um ficheiro existe
     */
    bool fileExists(const char* path) {
        if (!_initialized || !path) return false;
        prepareBus();
        bool exists = SD.exists(path);
        digitalWrite(_csPin, HIGH);
        return exists;
    }

    /**
     * Obtém o tamanho de um ficheiro em bytes
     */
    size_t getFileSize(const char* path) {
        if (!_initialized || !path) return 0;
        prepareBus();
        File file = SD.open(path, FILE_READ);
        if (!file || file.isDirectory()) {
            if (file) file.close();
            digitalWrite(_csPin, HIGH);
            return 0;
        }
        size_t size = file.size();
        file.close();
        digitalWrite(_csPin, HIGH);
        return size;
    }

    /**
     * Lê o conteúdo completo de um ficheiro de texto em uma String
     * @param path Caminho do ficheiro (ex: "/config.txt")
     * @param maxBytes Limite de bytes para ler (evita estouro de RAM)
     */
    String readFile(const char* path, size_t maxBytes = 4096) {
        if (!_initialized || !path) return String();
        prepareBus();

        File file = SD.open(path, FILE_READ);
        if (!file || file.isDirectory()) {
            if (file) file.close();
            digitalWrite(_csPin, HIGH);
            return String();
        }

        size_t toRead = file.size();
        if (toRead > maxBytes) toRead = maxBytes;

        String content;
        content.reserve(toRead + 1);

        uint8_t chunk[256];
        while (content.length() < toRead) {
            size_t want = toRead - content.length();
            if (want > sizeof(chunk)) want = sizeof(chunk);
            size_t n = file.read(chunk, want);
            if (n == 0) break;
            content.concat(reinterpret_cast<const char*>(chunk), n);
        }

        file.close();
        digitalWrite(_csPin, HIGH);
        return content;
    }

    /**
     * Lê bytes binários de um ficheiro
     */
    bool readFileBytes(const char* path, uint8_t* buffer, size_t maxLen, size_t &bytesRead) {
        bytesRead = 0;
        if (!_initialized || !path || !buffer || maxLen == 0) return false;
        prepareBus();

        File file = SD.open(path, FILE_READ);
        if (!file || file.isDirectory()) {
            if (file) file.close();
            digitalWrite(_csPin, HIGH);
            return false;
        }

        bytesRead = file.read(buffer, maxLen);
        file.close();
        digitalWrite(_csPin, HIGH);
        return true;
    }

    /**
     * Escreve (sobrescreve) dados em um ficheiro
     */
    bool writeFile(const char* path, const char* message) {
        if (!_initialized || !path || !message) return false;
        prepareBus();

        File file = SD.open(path, FILE_WRITE);
        if (!file) {
            digitalWrite(_csPin, HIGH);
            return false;
        }

        size_t written = file.print(message);
        file.close();
        digitalWrite(_csPin, HIGH);
        return (written > 0);
    }

    /**
     * Adiciona dados ao fim de um ficheiro (útil para logs e telemetria)
     */
    bool appendFile(const char* path, const char* message) {
        if (!_initialized || !path || !message) return false;
        prepareBus();

        File file = SD.open(path, FILE_APPEND);
        if (!file) {
            digitalWrite(_csPin, HIGH);
            return false;
        }

        size_t written = file.print(message);
        file.close();
        digitalWrite(_csPin, HIGH);
        return (written > 0);
    }

    /**
     * Apaga um ficheiro
     */
    bool deleteFile(const char* path, bool refreshInfo = false) {
        if (!_initialized || !path) return false;
        prepareBus();
        bool ok = SD.remove(path);
        digitalWrite(_csPin, HIGH);
        if (ok && refreshInfo) refreshStorageInfo();
        return ok;
    }

    /**
     * Cria um novo directório
     */
    bool createDir(const char* path) {
        if (!_initialized || !path || strlen(path) == 0) return false;
        prepareBus();
        bool ok = SD.mkdir(path);
        digitalWrite(_csPin, HIGH);
        return ok;
    }

    /**
     * Verifica se um directório existe via FatFs direto (f_opendir), evitando
     * a falha de VFSFileImpl/stat em diretórios raiz ou FAT16/FAT32 no Arduino-ESP32 3.x.
     */
    bool dirExists(const char* path) {
        if (!_initialized || !path || strlen(path) == 0) return false;
        String p = String(path);
        if (!p.startsWith("/")) p = "/" + p;
        while (p.length() > 1 && p.endsWith("/")) {
            p = p.substring(0, p.length() - 1);
        }
        if (p == "/") return true;

        prepareBus();
        FF_DIR dp;
        bool exists = openFatDir(p, dp);
        if (exists) {
            f_closedir(&dp);
        }
        return exists;
    }

    /**
     * Garante que um directório (e todos os pais) existe, criando recursivamente
     */
    bool ensureDir(const char* path) {
        if (!_initialized || !path || strlen(path) == 0) return false;
        String p = String(path);
        if (!p.startsWith("/")) p = "/" + p;
        while (p.length() > 1 && p.endsWith("/")) {
            p = p.substring(0, p.length() - 1);
        }
        if (p == "/") return true;
        if (dirExists(p.c_str())) return true;

        int idx = 1;
        while ((idx = p.indexOf('/', idx)) != -1) {
            String sub = p.substring(0, idx);
            if (sub.length() > 0 && sub != "/" && !dirExists(sub.c_str())) {
                createDir(sub.c_str());
            }
            idx++;
        }
        return createDir(p.c_str()) || dirExists(p.c_str());
    }

    /**
     * Apaga um directório (recursivamente com todo o conteúdo ou apenas se vazio).
     * Não permite apagar a raiz ("/").
     */
    bool deleteDir(const char* path, bool recursive = true) {
        if (!_initialized || !path || strlen(path) == 0) return false;

        String p = String(path);
        if (!p.startsWith("/")) p = "/" + p;
        while (p.length() > 1 && p.endsWith("/")) {
            p = p.substring(0, p.length() - 1);
        }
        if (p == "/" || p.length() == 0) return false;

        prepareBus();
        bool ok = true;
        if (recursive) {
            ok = removeDirRecursive(p.c_str());
        } else {
            ok = SD.rmdir(p.c_str());
        }
        if (ok) refreshStorageInfo();
        return ok;
    }

    /**
     * Lista ficheiros e pastas no monitor Serial ou outro Stream
     */
    void printDirectory(const char* dirPath = "/", uint8_t maxDepth = 2, Stream &out = Serial) {
        if (!_initialized) {
            out.println("[SD] Erro: Cartao SD nao montado!");
            return;
        }
        String targetDir = (dirPath && strlen(dirPath) > 0) ? String(dirPath) : String("/");
        if (!targetDir.startsWith("/")) targetDir = "/" + targetDir;
        while (targetDir.length() > 1 && targetDir.endsWith("/")) {
            targetDir = targetDir.substring(0, targetDir.length() - 1);
        }

        if (!dirExists(targetDir.c_str())) {
            out.printf("[SD] Nao foi possivel abrir o diretorio: %s\n", targetDir.c_str());
            return;
        }

        out.printf("\n--- Conteudo de '%s' (Cartao: %s | %llu MB) ---\n", 
                   targetDir.c_str(), getCardTypeStr(), getCardSizeMB());
        printDirInternal(targetDir.c_str(), 0, maxDepth, out);
        out.println("-------------------------------------------------");
    }

    /**
     * Retorna uma lista com os nomes dos ficheiros presentes no directório
     */
    std::vector<String> listFiles(const char* dirPath = "/") {
        std::vector<String> results;
        auto entries = listEntries(dirPath);
        for (const auto &e : entries) {
            if (!e.isDirectory) {
                results.push_back(e.name);
            }
        }
        return results;
    }

    struct SDFileEntry {
        String name;
        String path;
        size_t size;
        bool isDirectory;
    };

    /**
     * Retorna uma lista detalhada de ficheiros e pastas com tamanhos via FatFs nativo (f_opendir/f_readdir).
     * Contorna o bug do VFSFileImpl::openNextFile() / SD.open("/") no Arduino-ESP32 3.x e evita
     * abrir individualmente cada ficheiro com fopen() apenas para listar o directório.
     */
    std::vector<SDFileEntry> listEntries(const char* dirPath = "/") {
        std::vector<SDFileEntry> results;
        if (!_initialized) return results;

        prepareBus();

        String targetDir = (dirPath && strlen(dirPath) > 0) ? String(dirPath) : String("/");
        if (!targetDir.startsWith("/")) targetDir = "/" + targetDir;
        while (targetDir.length() > 1 && targetDir.endsWith("/")) {
            targetDir = targetDir.substring(0, targetDir.length() - 1);
        }

        FF_DIR dp;
        if (!openFatDir(targetDir, dp)) {
            return results;
        }

        FILINFO fno;
        while (true) {
            memset(&fno, 0, sizeof(fno));
            FRESULT res = f_readdir(&dp, &fno);
            if (res != FR_OK || fno.fname[0] == 0) {
                break;
            }
            if (strcmp(fno.fname, ".") == 0 || strcmp(fno.fname, "..") == 0) {
                continue;
            }
            if (fno.fattrib & 0x08) { // Ignorar entrada de Volume Label FAT
                continue;
            }

            SDFileEntry entry;
            entry.name = String(fno.fname);
            entry.isDirectory = (fno.fattrib & AM_DIR) != 0;
            entry.size = entry.isDirectory ? 0 : (size_t)fno.fsize;
            entry.path = (targetDir == "/") ? ("/" + entry.name) : (targetDir + "/" + entry.name);
            results.push_back(entry);
        }

        f_closedir(&dp);
        return results;
    }

    /**
     * Abre diretamente um ficheiro no SD Card para streaming/download
     */
    File openFile(const char* path, const char* mode = FILE_READ, bool create = false) {
        if (!_initialized || !path) return File();
        prepareBus();
        return SD.open(path, mode, create);
    }

    /**
     * Imprime informação detalhada do cartão SD no Serial
     */
    void printCardInfo(Stream &out = Serial) {
        if (!_initialized) {
            out.println("[SD] Nenhum cartao MicroSD pronto ou detetado.");
            return;
        }
        out.println("==========================================");
        out.println("          MICRO SD CARD DETETADO          ");
        out.println("==========================================");
        out.printf(" Tipo de Cartao : %s\n", getCardTypeStr());
        out.printf(" Capacidade     : %llu MB (%.2f GB)\n", getCardSizeMB(), getCardSizeMB() / 1024.0f);
        out.printf(" Espaco Total   : %llu MB\n", getTotalBytes() / (1024ULL * 1024ULL));
        out.printf(" Espaco Usado   : %llu MB\n", getUsedBytes() / (1024ULL * 1024ULL));
        out.printf(" Espaco Livre   : %llu MB\n", getFreeBytes() / (1024ULL * 1024ULL));
        out.printf(" Pino CS        : GPIO %d\n", _csPin);
        out.println("==========================================");
    }

private:
    bool _initialized;
    uint8_t _csPin;
    SPIClass *_spiBus;
    uint32_t _frequency;
    uint8_t _cardType;
    uint64_t _cardSizeMB;
    uint64_t _totalBytes;
    uint64_t _usedBytes;
    uint64_t _freeBytes;

    bool openFatDir(const String &cleanDir, FF_DIR &dp) {
        for (uint8_t drvIdx = 0; drvIdx < FF_VOLUMES; ++drvIdx) {
            String fatPath = String((char)('0' + drvIdx)) + ":" + cleanDir;
            FRESULT res = f_opendir(&dp, fatPath.c_str());
            if (res == FR_OK) {
                return true;
            }
            if (res == FR_NO_PATH) {
                return false;
            }
        }
        return false;
    }

    bool removeDirRecursive(const char* dirPath) {
        if (!dirExists(dirPath)) {
            return SD.remove(dirPath);
        }

        auto entries = listEntries(dirPath);
        bool allOk = true;
        for (const auto& item : entries) {
            if (item.isDirectory) {
                if (!removeDirRecursive(item.path.c_str())) {
                    allOk = false;
                }
            } else {
                if (!SD.remove(item.path.c_str())) {
                    allOk = false;
                }
            }
        }

        if (!SD.rmdir(dirPath)) {
            allOk = false;
        }

        return allOk;
    }

    void printDirInternal(const char* dirPath, uint8_t currentDepth, uint8_t maxDepth, Stream &out) {
        if (currentDepth > maxDepth) return;

        auto entries = listEntries(dirPath);
        for (const auto &e : entries) {
            for (uint8_t i = 0; i < currentDepth; i++) {
                out.print("  ");
            }
            if (e.isDirectory) {
                out.printf("[DIR]  %s\n", e.name.c_str());
                if (currentDepth < maxDepth) {
                    printDirInternal(e.path.c_str(), currentDepth + 1, maxDepth, out);
                }
            } else {
                out.printf("[FILE] %-20s %u bytes\n", e.name.c_str(), (unsigned int)e.size);
            }
        }
    }
};
