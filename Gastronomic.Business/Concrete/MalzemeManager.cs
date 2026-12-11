
using System;
using System.Collections.Generic;
using Gastronomic.Business.Abstract;
using Gastronomic.DataAccess.Abstract;
using Gastronomic.DataAccess.Concrete;
using Gastronomic.Entities.Abstract;
using Gastronomic.DataAccess.Abstract;
using Gastronomic.DataAccess.Concrete;
using Gastronomic.Entities.Abstract;

namespace Gastronomic.Business.Concrete
{
    public class MalzemeManager : IMalzemeService
    {
        private readonly IGenericRepository<Malzeme> _malzemeRepository;

        public MalzemeManager()
        {
            _malzemeRepository = new GenericRepository<Malzeme>();
        }

        public void TAdd(Malzeme entity)
        {
            if (string.IsNullOrWhiteSpace(entity.Ad))
                throw new ArgumentException("Malzeme adı boş bırakılamaz.");

            if (entity.BirimFiyat < 0)
                throw new ArgumentException("Birim fiyat negatif bir değer olamaz.");

            _malzemeRepository.Add(entity);
        }

        public void TDelete(Malzeme entity)
        {
            _malzemeRepository.Delete(entity);
        }

        public void TUpdate(Malzeme entity)
        {
            if (entity.BirimFiyat < 0)
                throw new ArgumentException("Günün birim fiyatı negatif olamaz.");

            _malzemeRepository.Update(entity);
        }

        public List<Malzeme> TGetAll()
        {
            return _malzemeRepository.GetAll();
        }

        public Malzeme TGetById(int id)
        {
            return _malzemeRepository.GetById(id);
        }

        public decimal PismisMaliyetHesapla(int malzemeId, decimal hedefGramaj)
        {
            var malzeme = _malzemeRepository.GetById(malzemeId);
            if (malzeme == null)
                throw new Exception("İstenen malzeme bulunamadı.");

            return malzeme.PismisMaliyetHesapla(hedefGramaj);
        }
    }
}