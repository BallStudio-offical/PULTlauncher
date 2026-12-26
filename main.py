from __future__ import annotations

import json
import sys
import urllib.request
from pathlib import Path

from PySide6.QtCore import QObject, QThread, Signal, Qt
from PySide6.QtGui import QFont
from PySide6.QtWidgets import (
    QApplication, QComboBox, QFrame, QHBoxLayout, QLabel, QMainWindow,
    QMessageBox, QPushButton, QProgressBar, QSlider, QStackedWidget,
    QVBoxLayout, QWidget
)

APP_DIR = Path.home() / ".pultlauncher"
CONFIG_FILE = APP_DIR / "settings.json"
MANIFEST_URL = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json"

STYLESHEET = """
* { font-family: 'Segoe UI'; }
QMainWindow, QWidget#root { background: #0b0e16; color: #e9edfa; }
QFrame#sidebar { background: #101522; border-right: 1px solid #202a3b; }
QLabel#brand { color: #f5f7ff; font-size: 25px; font-weight: 800; letter-spacing: 2px; }
QLabel#muted { color: #8995ad; }
QLabel#heroTitle { font-size: 34px; font-weight: 800; color: #ffffff; }
QLabel#sectionTitle { font-size: 22px; font-weight: 700; }
QFrame#hero, QFrame#panel { background: #131b2b; border: 1px solid #26344c; border-radius: 18px; }
QPushButton { background: #1b2639; color: #e9edfa; border: 1px solid #2b3b56; border-radius: 10px; padding: 11px 16px; font-size: 14px; }
QPushButton:hover { background: #263752; }
QPushButton#primary { background: #7357ff; border: none; color: white; font-weight: 700; padding: 14px 28px; }
QPushButton#primary:hover { background: #876fff; }
QPushButton#nav { text-align: left; background: transparent; border: none; padding: 13px 15px; color: #aab5ca; }
QPushButton#nav:checked { background: #202b42; color: white; border-left: 3px solid #8a73ff; }
QComboBox { background: #0d1421; color: white; border: 1px solid #34445f; border-radius: 8px; padding: 10px; min-width: 180px; }
QSlider::groove:horizontal { height: 6px; background: #29364d; border-radius: 3px; }
QSlider::handle:horizontal { background: #8a73ff; width: 16px; margin: -5px 0; border-radius: 8px; }
QProgressBar { background: #202b3d; border: none; border-radius: 5px; height: 8px; text-align: center; }
QProgressBar::chunk { background: #8a73ff; border-radius: 5px; }
"""

class VersionWorker(QObject):
    finished = Signal(list)
    failed = Signal(str)

    def run(self):
        try:
            request = urllib.request.Request(
                MANIFEST_URL, headers={"User-Agent": "PULTLauncher/0.1"}
            )
            with urllib.request.urlopen(request, timeout=12) as response:
                data = json.loads(response.read().decode("utf-8"))
            versions = [
                item["id"] for item in data.get("versions", [])
                if item.get("type") == "release"
            ]
            self.finished.emit(versions)
        except Exception as exc:
            self.failed.emit(str(exc))


class PultWindow(QMainWindow):
    def __init__(self):
        super().__init__()
        self.setWindowTitle("PULT Launcher")
        self.resize(1120, 720)
        self.setMinimumSize(900, 600)
        self.versions = []
        self._thread = None
        self._worker = None
        self.settings = self.load_settings()
        self.build_ui()
        self.load_versions()

    def load_settings(self):
        APP_DIR.mkdir(parents=True, exist_ok=True)
        try:
            return json.loads(CONFIG_FILE.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError):
            return {"ram_gb": 4, "version": "latest-release"}

    def save_settings(self):
        APP_DIR.mkdir(parents=True, exist_ok=True)
        CONFIG_FILE.write_text(
            json.dumps(self.settings, indent=2), encoding="utf-8"
        )

    def build_ui(self):
        root = QWidget()
        root.setObjectName("root")
        outer = QHBoxLayout(root)
        outer.setContentsMargins(0, 0, 0, 0)
        outer.setSpacing(0)

        sidebar = QFrame()
        sidebar.setObjectName("sidebar")
        sidebar.setFixedWidth(220)
        side = QVBoxLayout(sidebar)
        side.setContentsMargins(18, 26, 18, 20)
        brand = QLabel("PULT")
        brand.setObjectName("brand")
        side.addWidget(brand)
        tagline = QLabel("MINECRAFT LAUNCHER")
        tagline.setObjectName("muted")
        side.addWidget(tagline)
        side.addSpacing(35)

        self.stack = QStackedWidget()
        self.pages = [self.home_page(), self.versions_page(), self.settings_page()]
        labels = ["⌂   Главная", "▦   Версии", "⚙   Настройки"]
        self.nav_buttons = []
        for index, label in enumerate(labels):
            button = QPushButton(label)
            button.setObjectName("nav")
            button.setCheckable(True)
            button.setChecked(index == 0)
            button.clicked.connect(lambda checked=False, i=index: self.navigate(i))
            side.addWidget(button)
            self.nav_buttons.append(button)
        side.addStretch()
        note = QLabel("PULT Launcher  •  Preview")
        note.setObjectName("muted")
        side.addWidget(note)

        for page in self.pages:
            self.stack.addWidget(page)
        outer.addWidget(sidebar)
        outer.addWidget(self.stack, 1)
        self.setCentralWidget(root)

    def page_shell(self, title, subtitle):
        page = QWidget()
        layout = QVBoxLayout(page)
        layout.setContentsMargins(38, 32, 38, 32)
        layout.setSpacing(18)
        heading = QLabel(title)
        heading.setObjectName("sectionTitle")
        sub = QLabel(subtitle)
        sub.setObjectName("muted")
        layout.addWidget(heading)
        layout.addWidget(sub)
        return page, layout

    def home_page(self):
        page, layout = self.page_shell(
            "Главная", "Всё необходимое для запуска Minecraft — в одном месте."
        )
        hero = QFrame()
        hero.setObjectName("hero")
        box = QVBoxLayout(hero)
        box.setContentsMargins(30, 28, 30, 28)
        eyebrow = QLabel("ВАША СЛЕДУЮЩАЯ ИГРА НАЧИНАЕТСЯ ЗДЕСЬ")
        eyebrow.setObjectName("muted")
        title = QLabel("Твой Minecraft.\nТвои правила.")
        title.setObjectName("heroTitle")
        desc = QLabel("Управляй версиями, настройками и игровыми профилями.")
        desc.setObjectName("muted")
        box.addWidget(eyebrow)
        box.addSpacing(12)
        box.addWidget(title)
        box.addWidget(desc)
        box.addSpacing(15)

        controls = QHBoxLayout()
        self.home_version = QComboBox()
        self.home_version.currentTextChanged.connect(self.version_changed)
        controls.addWidget(QLabel("Версия"))
        controls.addWidget(self.home_version)
        controls.addStretch()
        self.play_button = QPushButton("УСТАНОВИТЬ / ЗАПУСТИТЬ")
        self.play_button.setObjectName("primary")
        self.play_button.clicked.connect(self.launch_notice)
        controls.addWidget(self.play_button)
        box.addLayout(controls)
        layout.addWidget(hero)

        info = QHBoxLayout()
        for heading, body in [
            ("ВЕРСИИ", "Официальный каталог Minecraft"),
            ("ПРОФИЛИ", "Раздельные настройки сборок"),
            ("БЕЗОПАСНОСТЬ", "Без сторонних установщиков"),
        ]:
            panel = QFrame()
            panel.setObjectName("panel")
            p = QVBoxLayout(panel)
            h = QLabel(heading)
            h.setObjectName("muted")
            b = QLabel(body)
            b.setWordWrap(True)
            b.setStyleSheet("font-size: 15px; font-weight: 600;")
            p.addWidget(h)
            p.addWidget(b)
            info.addWidget(panel)
        layout.addLayout(info)
        layout.addStretch()
        self.status_label = QLabel("Подключение к каталогу версий…")
        self.status_label.setObjectName("muted")
        layout.addWidget(self.status_label)
        return page

    def versions_page(self):
        page, layout = self.page_shell(
            "Версии Minecraft", "Каталог релизов загружается из официального манифеста Mojang."
        )
        panel = QFrame()
        panel.setObjectName("panel")
        p = QVBoxLayout(panel)
        self.version_count = QLabel("Загрузка списка версий…")
        self.version_count.setObjectName("sectionTitle")
        self.version_list = QComboBox()
        self.version_list.currentTextChanged.connect(self.version_changed)
        refresh = QPushButton("Обновить список")
        refresh.clicked.connect(self.load_versions)
        p.addWidget(self.version_count)
        p.addWidget(self.version_list)
        p.addWidget(refresh, alignment=Qt.AlignmentFlag.AlignLeft)
        layout.addWidget(panel)
        layout.addStretch()
        return page

    def settings_page(self):
        page, layout = self.page_shell(
            "Настройки", "Параметры будут сохранены на этом компьютере."
        )
        panel = QFrame()
        panel.setObjectName("panel")
        p = QVBoxLayout(panel)
        title = QLabel("Оперативная память")
        title.setObjectName("sectionTitle")
        self.ram_value = QLabel(f'{self.settings.get("ram_gb", 4)} ГБ')
        self.ram_value.setObjectName("muted")
        self.ram_slider = QSlider(Qt.Orientation.Horizontal)
        self.ram_slider.setRange(2, 16)
        self.ram_slider.setValue(int(self.settings.get("ram_gb", 4)))
        self.ram_slider.valueChanged.connect(self.ram_changed)
        p.addWidget(title)
        p.addWidget(self.ram_value)
        p.addWidget(self.ram_slider)
        p.addSpacing(12)
        java = QLabel("Java и аргументы JVM появятся в следующем этапе.")
        java.setObjectName("muted")
        java.setWordWrap(True)
        p.addWidget(java)
        layout.addWidget(panel)
        layout.addStretch()
        return page

    def navigate(self, index):
        self.stack.setCurrentIndex(index)
        for i, button in enumerate(self.nav_buttons):
            button.setChecked(i == index)

    def load_versions(self):
        self.status_label.setText("Загружаем официальный список версий…")
        self.version_count.setText("Загрузка списка версий…")
        self._thread = QThread()
        self._worker = VersionWorker()
        self._worker.moveToThread(self._thread)
        self._thread.started.connect(self._worker.run)
        self._worker.finished.connect(self.versions_loaded)
        self._worker.failed.connect(self.versions_failed)
        self._worker.finished.connect(self._thread.quit)
        self._worker.failed.connect(self._thread.quit)
        self._thread.finished.connect(self._worker.deleteLater)
        self._thread.finished.connect(self._thread.deleteLater)
        self._thread.start()

    def versions_loaded(self, versions):
        self.versions = versions
        for combo in (self.home_version, self.version_list):
            combo.blockSignals(True)
            combo.clear()
            combo.addItems(versions)
            preferred = self.settings.get("version", "latest-release")
            if preferred in versions:
                combo.setCurrentText(preferred)
            combo.blockSignals(False)
        self.version_count.setText(f"Найдено релизов: {len(versions)}")
        self.status_label.setText("Каталог версий успешно загружен.")
        self.version_changed(self.home_version.currentText())

    def versions_failed(self, error):
        self.status_label.setText("Не удалось загрузить каталог. Проверь подключение к интернету.")
        self.version_count.setText("Каталог временно недоступен")
        self.version_count.setToolTip(error)

    def version_changed(self, version):
        if version:
            self.settings["version"] = version
            self.save_settings()

    def ram_changed(self, value):
        self.ram_value.setText(f"{value} ГБ")
        self.settings["ram_gb"] = value
        self.save_settings()

    def launch_notice(self):
        QMessageBox.information(
            self, "PULT Launcher",
            "Это первая версия интерфейса. Установка игровых файлов и запуск "
            "появятся после добавления официального механизма авторизации Microsoft."
        )


def main():
    app = QApplication(sys.argv)
    app.setApplicationName("PULT Launcher")
    app.setFont(QFont("Segoe UI", 10))
    app.setStyleSheet(STYLESHEET)
    window = PultWindow()
    window.show()
    sys.exit(app.exec())


if __name__ == "__main__":
    main()
