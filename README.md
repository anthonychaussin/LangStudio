# <img src="https://github.com/user-attachments/assets/5ce46e41-9e6b-4f25-8d4c-2ec4c15973f8" width="40" height="40"> LangStudio 

**LangStudio** est une application desktop open source qui simplifie la gestion des fichiers de traduction pour les projets Angular utilisant `@ngx-translate`.  
Conçue pour les développeurs, par un développeur. 🛠️  

![LangStudio](https://github.com/user-attachments/assets/8c66c249-b6e2-49b3-a1d3-f02e049e6aa5)

---

## 📦 Fonctionnalités  

- ✔️ Visualisation des clés sous forme d'arborescence  
- ✔️ Edition directe des traductions avec détection des langues manquantes  
- ✔️ Mise en évidence des clés incomplètes  
- ✔️ Recherche instantanée dans les clés et valeurs  
- ✔️ Filtres dynamiques (afficher uniquement les traductions incomplètes)  
- ✔️ Interface moderne (C# WPF + Material Design)  
- ✔️ Thème clair/sombre synchronisé avec le système  
- ✔️ **100% Gratuit & Open Source**  

---

## 📥 Téléchargement  

👉 [Consultez la page des téléchargements](http://vps-1dc2aeb1.vps.ovh.net/LangStudio/)

![LangStudioWebSite](https://github.com/user-attachments/assets/d3fd154a-734e-4115-a719-a199375481c0)

| Architecture | Téléchargement          |
|--------------|-------------------------|
| Windows x64  | [Télécharger](http://vps-1dc2aeb1.vps.ovh.net/LangStudio/win-x64) |
| Windows ARM64| [Télécharger](http://vps-1dc2aeb1.vps.ovh.net/LangStudio/win-arm64) |
| Windows x86  | [Télécharger](http://vps-1dc2aeb1.vps.ovh.net/LangStudio/win-x86) |

---

## 🚀 Comment ça fonctionne ?  

1. Ouvrez l'application  
2. Sélectionnez le dossier contenant vos fichiers JSON de traduction (`en.json`, `fr.json`, etc.)  
3. Visualisez, éditez, filtrez et complétez vos traductions directement depuis l'interface  
4. Sauvegardez et vos fichiers JSON sont mis à jour instantanément  

---

## 🎯 À venir  

- 📄 Export/Import des traductions en CSV/Excel

---

## 🤖 Moteur IA NLLB

La solution contient maintenant un projet dedie: `LangStudio.TranslationEngine`.

- Moteur NLLB en local uniquement (pas d'appel internet)
- Contrats clairs (`ITranslationEngine`, `TranslationRequest`, `TranslationResult`)
- Prise en charge des codes langues NLLB/FLORES (ex: `fra_Latn`, `eng_Latn`)
- Tests unitaires dans `LangStudioTests/TranslationEngine`

---

## 🧅 Architecture Onion

La solution est maintenant structuree par couches:

- `LangStudio.Domain`: entites metier (`TranslationEntry`, `TranslationLine`, `TranslationNode`)
- `LangStudio.Application`: cas d'usage et orchestration (`TranslationWorkflow`, resolvers, mapping langues)
- `LangStudio.TranslationEngine`: infrastructure de traduction locale ONNX
- `LangStudio`: couche Presentation (WPF / ViewModel)

Le `MainViewModel` delegue la logique de traduction a la couche Application.

---

## 🚀 Publication

Commande recommandee:

```powershell
dotnet publish LangStudio\LangStudio.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=false
```

Pour la traduction locale NLLB en build publiee:

1. Placez les fichiers modele dans `models/nllb-onnx` (copie automatique a la publication), ou
2. Definissez `LANGSTUDIO_NLLB_ONNX_DIR` vers le dossier modele.

En cas d'absence des fichiers, l'application affiche maintenant un message d'erreur explicite indiquant le dossier attendu.

---

## 👨‍💻 Contribuer  

Les contributions sont les bienvenues !  
Si vous souhaitez proposer une fonctionnalité, corriger un bug ou simplement échanger, ouvrez une issue ou une pull request.

---

## 📚 Licence  

Ce projet est distribué sous licence **MIT** – libre à vous de l'utiliser, le modifier et le partager.  

---

**Made with ❤️ by [Anthony Chaussin](https://www.linkedin.com/in/anthonychaussin/)**  
