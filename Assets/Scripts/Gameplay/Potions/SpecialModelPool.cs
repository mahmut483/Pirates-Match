using System;
using System.Collections.Generic;
using UnityEngine;
using Match3.Shared;

namespace Match3.Gameplay.Potions
{
    // Özel taşların 3D modelleri, bütün tahta için ortak. Her taş dört modeli kendi içinde
    // taşısaydı bölüm açılırken binlerce kapalı obje kurulurdu.
    //
    // Alınan model taşın çocuğu olur; kapatılınca kendiliğinden boşa çıkar.
    public sealed class SpecialModelPool : MonoBehaviour
    {
        [SerializeField] private BombModel bomb;
        [SerializeField] private RocketModel rocket;
        [SerializeField] private PropellerModel propeller;
        [SerializeField] private LightBallModel lightBall;

        [Tooltip("Baştan hazırlanan bomba, roket ve pervane sayısı. Yetmezse yenisi oyun sırasında kurulur.")]
        [SerializeField, Min(0)] private int prewarm = 10;

        [Tooltip("Baştan hazırlanan ışık topu sayısı.")]
        [SerializeField, Min(0)] private int lightBallPrewarm = 3;

        private readonly Dictionary<Type, ComponentPool<SpecialModel>> pools = new();

        public void Initialize(Transform parent)
        {
            Add(bomb, prewarm);
            Add(rocket, prewarm);
            Add(propeller, prewarm);
            Add(lightBall, lightBallPrewarm);

            void Add(SpecialModel prefab, int count) =>
                pools[prefab.GetType()] = new ComponentPool<SpecialModel>(prefab, parent, count);
        }

        // Kapalı döner; açmak alanın işi.
        public T Take<T>(Transform gem) where T : SpecialModel
        {
            SpecialModel model = pools[typeof(T)].Get();
            model.transform.SetParent(gem, worldPositionStays: false);

            return (T)model;
        }
    }
}
