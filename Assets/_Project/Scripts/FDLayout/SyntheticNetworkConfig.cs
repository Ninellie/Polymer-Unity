using System;
using System.Collections.Generic;
using Core.Models;
using UnityEngine;

namespace Polymer.Services.SyntheticLoader
{
    [CreateAssetMenu(fileName = "SyntheticNetworkConfig", menuName = "Polymer/Synthetic Network Config")]
    public class SyntheticNetworkConfig : ScriptableObject
    {
        [Serializable]
        public class RoleSettings
        {
            public string name;
            public Color color;

            public RoleSettings(string name, Color color)
            {
                this.name = name;
                this.color = color;
            }
        }

        [Header("Размер")]
        [Tooltip("Сколько всего устройств создать")]
        [SerializeField, Min(10)] private int deviceCount = 150000;

        [Tooltip("Одинаковое значение даёт одинаковый граф")]
        [SerializeField] private int seed = 1;

        [Header("Скелет сети")]
        [SerializeField, Min(1)] private int coreRouterCount = 2;

        [Tooltip("Один свитч доступа на столько устройств всей сети")]
        [SerializeField, Min(2)] private int devicesPerAccessSwitch = 30;

        [Tooltip("Сколько свитчей доступа висит на одном свитче распределения")]
        [SerializeField, Min(1)] private int accessPerDistribution = 24;

        [Tooltip("Для каждого свитча доступа случайно выбирается число портов из списка")]
        [SerializeField] private int[] accessPortOptions = { 24, 48 };

        [Header("Случайность")]
        [Tooltip("Доля свитчей доступа с резервной связью ко второму распределению")]
        [SerializeField, Range(0f, 1f)] private float backupLinkChance = 0.2f;

        [Tooltip("Шанс, что очередное устройство окажется малым свитчом со своей веткой")]
        [SerializeField, Range(0f, 1f)] private float localSwitchChance = 0.02f;

        [SerializeField, Min(2)] private int localSwitchPorts = 8;

        [Header("Роли")]
        [SerializeField] private RoleSettings core = new("Core", Color.red);
        [SerializeField] private RoleSettings distribution = new("Distribution", new Color(1f, 0.6f, 0f));
        [SerializeField] private RoleSettings access = new("Access", Color.yellow);
        [SerializeField] private RoleSettings localSwitch = new("Local switch", Color.blue);
        [SerializeField] private RoleSettings endpoint = new("Endpoint", Color.magenta);

        /// <summary>Заполняет appData сгенерированными устройствами и кабелями.</summary>
        public void Generate(ApplicationData appData)
        {
            var random = new System.Random(seed);
            // Каждый элемент списка - один свободный порт, значение - Id свитча
            var freePorts = new List<int>();

            appData.Devices.Clear();
            appData.Cables.Clear();

            var cores = new int[coreRouterCount];
            for (var i = 0; i < cores.Length; i++)
            {
                cores[i] = AddDevice(appData, core);
                for (var j = 0; j < i; j++) Connect(appData, cores[j], cores[i]);
            }

            var accessCount = Mathf.Max(1, deviceCount / devicesPerAccessSwitch);
            var distributions = new int[Mathf.CeilToInt(accessCount / (float)accessPerDistribution)];

            for (var i = 0; i < distributions.Length; i++)
            {
                distributions[i] = AddDevice(appData, distribution);
                foreach (var coreId in cores) Connect(appData, coreId, distributions[i]);
            }

            for (var i = 0; i < accessCount; i++)
            {
                var id = AddDevice(appData, access);
                var main = i % distributions.Length;
                Connect(appData, distributions[main], id);

                if (distributions.Length > 1 && random.NextDouble() < backupLinkChance)
                    Connect(appData, distributions[(main + 1) % distributions.Length], id);

                OpenPorts(freePorts, id, accessPortOptions[random.Next(accessPortOptions.Length)]);
            }

            while (appData.Devices.Count < deviceCount && freePorts.Count > 0)
            {
                var parentId = TakePort(freePorts, random);
                var isSwitch = random.NextDouble() < localSwitchChance;
                var id = AddDevice(appData, isSwitch ? localSwitch : endpoint);
                Connect(appData, parentId, id);

                if (isSwitch) OpenPorts(freePorts, id, localSwitchPorts);
            }

            if (appData.Devices.Count < deviceCount)
                Debug.LogWarning($"Свободные порты кончились: создано {appData.Devices.Count} из {deviceCount}");

            appData.Loaded = true;
        }

        private static int AddDevice(ApplicationData appData, RoleSettings role)
        {
            var id = appData.Devices.Count + 1;
            appData.Devices.Add(new Device
            {
                Id = id,
                Name = $"{role.name} {id}",
                Role = new DeviceRole
                {
                    Name = role.name,
                    Color = "#" + ColorUtility.ToHtmlStringRGB(role.color)
                }
            });
            return id;
        }

        private static void Connect(ApplicationData appData, int fromId, int toId)
        {
            appData.Cables.Add(new Cable
            {
                Id = appData.Cables.Count + 1,
                FromDeviceId = fromId,
                ToDeviceId = toId
            });
        }

        private static void OpenPorts(List<int> freePorts, int switchId, int count)
        {
            for (var i = 0; i < count; i++) freePorts.Add(switchId);
        }

        private static int TakePort(List<int> freePorts, System.Random random)
        {
            var index = random.Next(freePorts.Count);
            var switchId = freePorts[index];
            freePorts[index] = freePorts[freePorts.Count - 1];
            freePorts.RemoveAt(freePorts.Count - 1);
            return switchId;
        }
    }
}