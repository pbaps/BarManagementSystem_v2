using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;
using System.Web.Mvc;
using BarManagementSystem_v2.Models;

namespace BarManagementSystem_v2.Areas.Members.ViewModels
{
    public class CompleteProfileViewModel
    {
        public int Id { get; set; }

        // === حقول المرحلة الأولى (البيانات الأساسية) ===
        [Required(ErrorMessage = "الاسم العربي مطلوب")]
        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        [Required(ErrorMessage = "رقم الهوية مطلوب")]
        public string NationalIdNumber { get; set; }

        [Required]
        public int NationalIdTypeId { get; set; }

        [Required]
        public string Nationality { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        public string BirthPlace { get; set; }

        [Required]
        public int GenderId { get; set; }

        public string Governorate { get; set; }
        public string City { get; set; }
        public string Street { get; set; }
        public string SupervisorName { get; set; }

        public string PersonalPhotoPath { get; set; }

        // === القوائم المنسدلة (Dropdowns) ===
        public SelectList NationalIdTypes { get; set; }
        public SelectList Genders { get; set; }
        public SelectList Countries { get; set; }
        public SelectList QualificationTypes { get; set; }
        public SelectList AttachmentTypes { get; set; }

        // === المرفقات الأساسية ===
        public HttpPostedFileBase PersonalPhoto { get; set; }
        public HttpPostedFileBase NonCriminalCertificate { get; set; }
        public HttpPostedFileBase SupervisorApprovalLetter { get; set; }
        public HttpPostedFileBase GoodConductCertificate { get; set; }
        public HttpPostedFileBase NonEmploymentAffidavit { get; set; }


        public HttpPostedFileBase NonMilitaryCertificate { get; set; }
        public HttpPostedFileBase NonCivilCertificate { get; set; }

        // === المؤهلات العليا ===
        public bool HasMasters { get; set; }
        public string MastersSpecialization { get; set; }
        public int? MastersYear { get; set; }
        public HttpPostedFileBase MastersCertificate { get; set; }

        public bool HasPhD { get; set; }
        public string PhDSpecialization { get; set; }
        public int? PhDYear { get; set; }
        public HttpPostedFileBase PhDCertificate { get; set; }

        // === حقول الجداول ===
        public List<Qualification> Qualifications { get; set; } = new List<Qualification>();
        public List<Attachment> Attachments { get; set; } = new List<Attachment>();

        // === الكلاسات الفرعية للإضافة عبر الـ Modals ===
        public QualificationUploadViewModel NewQualification { get; set; } = new QualificationUploadViewModel();
        public AttachmentUploadViewModel NewAttachment { get; set; } = new AttachmentUploadViewModel();
    }

    // --- الكلاسات الفرعية ---
    public class QualificationUploadViewModel
    {
        [Required]
        public int QualificationTypeId { get; set; }
        [Required]
        public string UniversityName { get; set; }
        public string Faculty { get; set; }
        public string Specialization { get; set; }
        [Required]
        public int GraduationYear { get; set; }
        public double? GradePercentage { get; set; }
    }

    public class AttachmentUploadViewModel
    {
        [Required]
        public int AttachmentTypeId { get; set; }
        [Required]
        public HttpPostedFileBase File { get; set; }
    }
}