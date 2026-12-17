# Unity scene setup

The Main scene is the Android startup entry point. During the early prototype stage, Room013Bootstrap creates temporary room geometry and the player rig at runtime.

Production migration is in progress:
- URP, Enhanced Touch and AI Navigation are the selected free Unity foundation.
- CC0 models and PBR maps are downloaded by Tools/prepare_free_assets.py during the cloud build.
- The desk, cassette player and industrial ceiling light are loaded through Resources when present.
- The runtime primitive geometry remains fallback/blockout content only; it is not the intended final environment.

The final location must become an authored Unity scene with reusable modular prefabs, baked lighting, reflection probes and scalable mobile quality settings. Do not treat the current runtime bootstrap as the finished scene architecture.
