import { BackEndDev, PythonLogo, ReactLogo, UXUILogo, WebDevLogo, NextJSLogo} from "./Images";


const courses = [
  {
    id: 1,
    images: WebDevLogo,
    name: "Web Development",
    courseCode: "WD-101",
    duration: "3 Months",
    level: "Beginner",
    instructor: "Shahryar Jameel",
    mode: "Onsite",
    description: "Learn HTML, CSS, JavaScript, and React from scratch.",
  },
  {
    id: 2,
    name: "React Development",
    images: ReactLogo,
    courseCode: "RD-201",
    duration: "2 Months",
    level: "Intermediate",
    instructor: "Bilal Pasha",
    mode: "Online",
    description: "Build modern single-page applications using React.",
  },
  {
    id: 3,
    name: "Backend Development",
    images: BackEndDev,
    courseCode: "BD-301",
    duration: "4 Months",
    level: "Advanced",
    instructor: "Basharaat Ullah",
    mode: "Onsite",
    description: "Master Node.js, Express, and MongoDB.",
  },
  {
    id: 4,
    name: "UI / UX Design",
    images: UXUILogo,
    courseCode: "UX-102",
    duration: "2 Months",
    level: "Beginner",
    instructor: "Ayesha Noor",
    mode: "Hybrid",
    description: "Design user-friendly and modern interfaces.",
  },
  {
    id: 5,
    name: "Python Programming",
    images: PythonLogo,
    courseCode: "PY-110",
    duration: "3 Months",
    level: "Beginner",
    instructor: "Bilal Hassan",
    mode: "Online",
    description: "Learn Python fundamentals for web and data science.",
  },
  {
    id: 6,
    name: "Next.js",
    images: NextJSLogo,
    courseCode: "NXJ-319",
    duration: "4 months",
    level: "Intermediate",
    instructor: "Bilal Pasha",
    mode: "In person",
    description: "Learn Next js fundamentals for web development"
  }

];

export default courses;
