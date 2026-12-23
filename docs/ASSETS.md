# Private Assets Submodule

Read this when you add or change art, models or their `.import` files. Moved out of CLAUDE.md, which keeps only the
rules most tasks need. Notes about this area belong here.

All art and models live in the private repo `TychoHenzen/cardcleaner-assets`, a git submodule mounted at `Assets/` (so
`res://Assets/...` resolves there). It holds the former `Graphics/` folder as `Assets/Graphics/`, the Synty files in
`Assets/Synty/`, the card, terrain and material resources, and the Godot `.import` files (tracked there so UIDs stay
stable). It does not use Git LFS (about 75 MB, no file over 5 MB); revisit if a single file passes 50 MB.

- Clone with `git clone --recurse-submodules`, or run `git submodule update --init` in an existing clone. An empty
  `Assets/` means the submodule is not initialised.
- Changing an asset is two commits: commit and push inside `Assets/` first, then commit the updated `Assets` pointer in
  this repo. Pushing the pointer before the submodule commit breaks CI.
- No model may name a `.psd` texture (`ModelPsdReferenceTest`). Godot loads every texture a model names while it
  imports the model and has no loader for `.psd`, so each one puts `Can't open file from path` errors in a cold import
  log. Synty FBX files name their source `.psd`, and Send to Project copies a model as it is, so before you commit one,
  run `node tools/strip-psd/strip-psd.mjs Assets` from the repository root. It removes the `Texture` and `Video`
  objects that name a `.psd`, with their connections and definition counts, from every binary `.fbx` under `Assets/`,
  and keeps the other records as they were. The mesh looks the same without them: `ShopArtSlot` applies the pack atlas,
  and an Asset Manager export takes its texture from the `.tres` material that its `.import` names.
- A model that names any other texture file that `Assets/` does not hold prints the same errors, and `strip-psd` leaves
  it. Remove its `Texture` and `Video` objects, and set the diffuse colour of each material that used them to white,
  because Godot draws a material that names a texture in white and would otherwise import its own colour (#747).
- CI fetches the submodule with the read-only deploy key in the `ASSETS_DEPLOY_KEY` secret
  (`.github/actions/checkout-assets`). The project cannot load without `Assets/`, so the step fails when the key is
  unavailable. The key is stored twice, as an Actions secret and as a Dependabot secret, because workflow runs that
  Dependabot pull requests start read only Dependabot secrets; fork pull requests read neither and fail at that step.
- The Dependabot nuget updater clones with `--recurse-submodules` before any workflow runs and cannot use the SSH deploy
  key, because Dependabot git registries take a username and password. `.github/dependabot.yml` gives it the
  `github-assets` registry (type git, https://github.com, username x-access-token, password from the `ASSETS_READ_TOKEN`
  Dependabot secret). That secret is a fine-grained token with Contents read-only on CardCleaner and cardcleaner-assets;
  it includes CardCleaner because the credential is keyed on the host github.com, so the updater may use it for the main
  clone too. NuGet security updates use the same entry. When the token expires every nuget run fails again with
  `job_repo_not_found` and "Failed to clone 'Assets'"; the fix is a new token with the same scope stored with
  `gh secret set ASSETS_READ_TOKEN --app dependabot --repo TychoHenzen/cardcleaner`. The github-actions updater needs
  neither credential.
- `Z:\Tycho\Projects\Assets` is our internal asset collection and the Asset Manager workspace. Whenever new assets are
  needed, look there first. Assets are added with the Asset Manager editor tab (`addons/asset_manager`): it exports to
  `res://Assets/<Type>/` (export roots under `[asset_manager]` in `project.godot`). Export the individual assets you
  need; never copy a whole source pack into the repo. The Synty packs are under `Z:\Tycho\Projects\Assets\_extracted\3d`
  (one `POLY_*` folder per pack, each a converted Godot project; the source FBX files of the NewYork and Megapolis packs
  sit in its `.godot\unidot_temp`, and several packs hold only imported `.scn` caches).
