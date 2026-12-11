using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets.Plugins.SmartLevelsMap.Scripts
{
    public class LevelsMap : MonoBehaviour
    {
        private static LevelsMap _instance;
        private Material campaignTrailMaterial;
        private MapLevel recommendedLevel;
        private static IMapProgressManager _mapProgressManager = new PlayerPrefsMapProgressManager();

        public bool IsGenerated;

        public MapLevel MapLevelPrefab;
        public Transform CharacterPrefab;
        public int Count = 10;

        public WaypointsMover WaypointsMover;
        public MapLevel CharacterLevel;
        public TranslationType TranslationType;

        public bool StarsEnabled;
		public StarsType StarsType;

		public bool ScrollingEnabled;
		public MapCamera MapCamera;

        public bool IsClickEnabled;
        public bool IsConfirmationEnabled;

        public void Awake()
        {
            _instance = this;
        }

        public void OnDestroy()
        {
            _instance = null;
            if (campaignTrailMaterial != null)
                Destroy(campaignTrailMaterial);
        }

        public void Start()
        {
            if (IsGenerated)
            {
                AddCampaignLevels();
                Reset();
            }
        }

        private void AddCampaignLevels()
        {
            MapLevel last = GetMapLevels().LastOrDefault();
            if (last == null || last.Number != 55 || Count <= last.Number)
                return;

            var camera = FindFirstObjectByType<MapCamera>();
            Vector3 origin = last.transform.position;
            const float levelSpacing = 0.74f;
            float topPadding = camera != null ? camera.Camera.orthographicSize + 1f : 6f;
            float campaignTop = origin.y + (Count - last.Number) * levelSpacing + topPadding;
            var chapterColors = new[] { new Color(0.70f, 0.39f, 0.81f), new Color(0.42f, 0.72f, 0.68f), new Color(0.80f, 0.47f, 0.35f) };
            var background = GameObject.Find("map_04")?.GetComponent<SpriteRenderer>();
            var chapterStarts = new[] { 56, 70, 85 };
            var chapterTitles = new[] { "Witch's Candleworks", "Stone Graveyard", "Haunted Clocktower" };
            var waypoints = WaypointsMover != null && WaypointsMover.Path != null ? WaypointsMover.Path.Waypoints : null;
            int insertionIndex = waypoints == null ? 0 : waypoints.IndexOf(last.PathPivot) + 1;
            if (waypoints != null && insertionIndex == 0)
            {
                waypoints.Add(last.PathPivot);
                insertionIndex = waypoints.Count;
            }
            var points = new List<Vector3> { origin };
            for (int id = 56; id <= Count; id++)
            {
                int chapter = id < 70 ? 0 : id < 85 ? 1 : 2;
                float step = id - 55;
                float x = Mathf.Lerp(origin.x, 0f, Mathf.Min(step / 3f, 1f));
                x += Mathf.Sin(step * 0.59f) * 1.75f * Mathf.Min(step / 3f, 1f);
                var position = new Vector3(x, origin.y + step * levelSpacing, origin.z);
                MapLevel level = Instantiate(last, position, last.transform.rotation, last.transform.parent);
                level.name = "Level" + id;
                level.Number = id;
                waypoints?.Insert(insertionIndex++, level.PathPivot);
                points.Add(position);
                if (id != chapterStarts[chapter])
                    continue;

                if (background != null)
                {
                    float lowerEdge = chapter == 0 ? origin.y : position.y - levelSpacing * 0.5f;
                    float upperEdge = chapter == chapterStarts.Length - 1
                        ? campaignTop
                        : position.y + (chapterStarts[chapter + 1] - id - 0.5f) * levelSpacing;
                    var renderer = Instantiate(background);
                    renderer.name = chapterTitles[chapter] + " backdrop";
                    renderer.transform.position = new Vector3(0f, (lowerEdge + upperEdge) * 0.5f, background.transform.position.z);
                    var size = renderer.bounds.size;
                    var scale = renderer.transform.localScale;
                    scale.x *= 10f / size.x;
                    scale.y *= (upperEdge - lowerEdge) / size.y;
                    renderer.transform.localScale = scale;
                    renderer.color = chapterColors[chapter];
                }

                var title = new GameObject(chapterTitles[chapter]).AddComponent<TextMesh>();
                title.transform.position = new Vector3(-2.7f, position.y + 0.42f, origin.z);
                title.text = chapterTitles[chapter];
                title.characterSize = 0.18f;
                title.fontSize = 38;
                title.color = new Color(1f, 0.90f, 0.68f);
                title.GetComponent<MeshRenderer>().sortingOrder = 2;
            }

            var trail = new GameObject("Campaign trail").AddComponent<LineRenderer>();
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var material = new Material(shader);
                trail.sharedMaterial = material;
                campaignTrailMaterial = material;
            }
            trail.sortingOrder = -2;
            trail.startColor = trail.endColor = new Color(1f, 0.75f, 0.42f, 0.75f);
            trail.startWidth = trail.endWidth = 0.06f;
            trail.positionCount = points.Count;
            trail.SetPositions(points.ToArray());

            if (camera != null)
            {
                var bounds = camera.Bounds;
                var max = bounds.max;
                max.y = campaignTop;
                bounds.SetMinMax(bounds.min, max);
                camera.Bounds = bounds;
            }
        }

        private List<MapLevel> GetMapLevels()
        {
            return FindObjectsOfType<MapLevel>().OrderBy(ml => ml.Number).ToList();
        }

		private void Reset()
		{
            UpdateMapLevels();
			PlaceCharacterToLastUnlockedLevel();
			SetCameraToCharacter();
		}

        private void UpdateMapLevels()
        {
            if (recommendedLevel != null)
                recommendedLevel.SetRecommended(false);
            recommendedLevel = null;
            foreach (MapLevel mapLevel in GetMapLevels())
            {
                bool locked = IsLevelLocked(mapLevel.Number);
                mapLevel.UpdateState(_mapProgressManager.LoadLevelStarsCount(mapLevel.Number), locked);
                if (!locked)
                    recommendedLevel = mapLevel;
            }
            if (recommendedLevel != null)
                recommendedLevel.SetRecommended(true);
        }

        private void PlaceCharacterToLastUnlockedLevel()
		{
            if (recommendedLevel != null)
                TeleportToLevelInternal(recommendedLevel.Number, true);
		}
			                                                       	
		private void SetCameraToCharacter()
		{
			if (MapCamera == null)
				MapCamera = FindFirstObjectByType<MapCamera>();
			if (MapCamera != null)
				MapCamera.SetPosition(WaypointsMover.transform.position);
		}

        #region Events

        public static event EventHandler<LevelReachedEventArgs> LevelSelected;
        public static event EventHandler<LevelReachedEventArgs> LevelReached;

        #endregion

        #region Static API

		public static void CompleteLevel(int number)
		{
		    CompleteLevelInternal(number, 1);
		}

        public static void CompleteLevel(int number, int starsCount)
        {
            CompleteLevelInternal(number, starsCount);
        }

        internal static void OnLevelSelected(int number)
        {
            if (LevelSelected != null && !IsLevelLocked(number))  //need to fix in the map plugin
                LevelSelected(_instance, new LevelReachedEventArgs(number));

            if (!_instance.IsConfirmationEnabled)
                GoToLevel(number);
        }

        public static void GoToLevel(int number)
        {
            switch (_instance.TranslationType)
            {
                case TranslationType.Teleportation:
                    _instance.TeleportToLevelInternal(number, false);
                    break;
                case TranslationType.Walk:
                    _instance.WalkToLevelInternal(number);
                    break;
            }
        }

        public static bool IsLevelLocked(int number)
        {
            if (number <= 1)
                return false;

            return _mapProgressManager is PlayerPrefsMapProgressManager
                ? !PlayerPrefsMapProgressManager.IsCompleted(number - 1)
                : _mapProgressManager.LoadLevelStarsCount(number - 1) == 0;
        }

        public static void OverrideMapProgressManager(IMapProgressManager mapProgressManager)
        {
            _mapProgressManager = mapProgressManager;
        }

        public static void ClearAllProgress()
        {
            _instance.ClearAllProgressInternal();
        }

        public static bool IsStarsEnabled()
        {
            return _instance.StarsEnabled;
        }

        public static bool GetIsClickEnabled()
        {
            return _instance != null && _instance.IsClickEnabled;
        }

        internal static bool AllowsLevelSelection()
        {
            return _instance != null && (_instance.MapCamera == null || _instance.MapCamera.AllowsLevelSelection);
        }

        public static bool GetIsConfirmationEnabled()
        {
            return _instance.IsConfirmationEnabled;
        }

        #endregion

        private static void CompleteLevelInternal(int number, int starsCount)
        {
            if(IsLevelLocked(number))
            {
                Debug.Log(string.Format("Can't complete locked level {0}.", number));
            }
            else if (starsCount < 1 || starsCount > 3)
            {
                Debug.Log(string.Format("Can't complete level {0}. Invalid stars count {1}.", number, starsCount));
            }
            else
            {
                int curStarsCount = _mapProgressManager.LoadLevelStarsCount(number);
                int maxStarsCount = Mathf.Max(curStarsCount, starsCount);
                _mapProgressManager.SaveLevelStarsCount(number, maxStarsCount);

                if (_instance != null)
                    _instance.UpdateMapLevels();
            }
        }

        private void TeleportToLevelInternal(int number, bool isQuietly)
        {
            MapLevel mapLevel = GetLevel(number);
            if (mapLevel.IsLocked)
            {
                Debug.Log(string.Format("Can't jump to locked level number {0}.", number));
            }
            else
            {
                WaypointsMover.transform.position = mapLevel.PathPivot.transform.position;   //need to fix in the map plugin
                CharacterLevel = mapLevel;
                if (!isQuietly)
                    RaiseLevelReached(number);
            }
        }

        private void WalkToLevelInternal(int number)
        {
            MapLevel mapLevel = GetLevel(number);
            if (mapLevel.IsLocked)
            {
                Debug.Log(string.Format("Can't go to locked level number {0}.", number));
            }
            else
            {
                WaypointsMover.Move(CharacterLevel.PathPivot, mapLevel.PathPivot,
                    () =>
                    {
                        RaiseLevelReached(number);
                        CharacterLevel = mapLevel;
                    });
            }
        }

        private void RaiseLevelReached(int number)
        {
            MapLevel mapLevel = GetLevel(number);
            if (!string.IsNullOrEmpty(mapLevel.SceneName))
                Application.LoadLevel(mapLevel.SceneName);

            if (LevelReached != null)
                LevelReached(this, new LevelReachedEventArgs(number));
        }

        private MapLevel GetLevel(int number)
        {
            return GetMapLevels().SingleOrDefault(ml => ml.Number == number);
        }

        private void ClearAllProgressInternal()
        {
            foreach (MapLevel mapLevel in GetMapLevels())
                _mapProgressManager.ClearLevelProgress(mapLevel.Number);
            Reset();
        }

        public void SetStarsEnabled(bool bEnabled)
        {
            StarsEnabled = bEnabled;
            int starsCount = 0;
            foreach (MapLevel mapLevel in GetMapLevels())
            {
                mapLevel.UpdateStars(starsCount);
                starsCount = (starsCount + 1)%4;
                mapLevel.StarsHoster.gameObject.SetActive(bEnabled);
                mapLevel.SolidStarsHoster.gameObject.SetActive(bEnabled);
            }
        }

        public void SetStarsType(StarsType starsType)
        {
            StarsType = starsType;
            foreach (MapLevel mapLevel in GetMapLevels())
                mapLevel.UpdateStarsType(starsType);
        }

    }
}
